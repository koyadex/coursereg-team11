using System.Security.Cryptography;
using System.Text;
using CourseReg.Contracts.Common;
using CourseReg.Contracts.Identity;
using CourseReg.Modules.Identity.Application;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace CourseReg.Modules.Identity.Infrastructure.Security;

// Kết quả phát hành access JWT RS256 kèm thời điểm hết hạn UTC.
internal sealed record IssuedAccessToken(string Token, string TokenId, DateTimeOffset ExpiresAtUtc);

// Dịch vụ ký và xác minh access JWT RS256 hỗ trợ xoay khóa theo kid; tuyệt đối không ghi log vật liệu khóa.
public sealed class JwtTokenService : IAccessTokenValidator, IDisposable
{
    private static readonly Action<ILogger, string, Exception?> LogEphemeralDevKey =
        LoggerMessage.Define<string>(
            LogLevel.Warning,
            new EventId(2001, "JwtEphemeralDevKey"),
            "No JWT signing key is configured in Development. Generated an ephemeral in-memory RSA signing key with kid '{KeyId}'. Tokens become invalid after restart.");

    private static readonly string[] ValidAlgorithms = [SecurityAlgorithms.RsaSha256];

    private readonly IClock _clock;
    private readonly JsonWebTokenHandler _tokenHandler = new() { MapInboundClaims = false };
    private readonly string _issuer;
    private readonly string _audience;
    private readonly TimeSpan _accessTokenLifetime;
    private readonly TimeSpan _clockSkew;
    private readonly string _activeKeyId;
    private readonly RsaSecurityKey _activeSigningKey;
    private readonly SigningCredentials _signingCredentials;
    private readonly Dictionary<string, SecurityKey> _verificationKeys = new(StringComparer.Ordinal);
    private readonly List<RSA> _ownedRsaKeys = [];
    private bool _disposed;

    public JwtTokenService(
        IOptions<JwtOptions> options,
        IHostEnvironment environment,
        IClock clock,
        ILogger<JwtTokenService> logger)
    {
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(environment);
        ArgumentNullException.ThrowIfNull(clock);
        ArgumentNullException.ThrowIfNull(logger);

        _clock = clock;
        JwtOptions config = options.Value;

        if (config.AccessTokenMinutes != IdentityConstants.AccessTokenLifetimeMinutes)
        {
            if (config.AccessTokenMinutes is < 1 or > IdentityConstants.AccessTokenLifetimeMinutes)
            {
                throw new InvalidOperationException(
                    $"Jwt:AccessTokenMinutes must be between 1 and {IdentityConstants.AccessTokenLifetimeMinutes} per ADR-05.");
            }
        }

        if (config.ClockSkewSeconds is < 0 or > JwtOptions.MaxClockSkewSeconds)
        {
            throw new InvalidOperationException(
                $"Jwt:ClockSkewSeconds must be between 0 and {JwtOptions.MaxClockSkewSeconds}.");
        }

        _accessTokenLifetime = TimeSpan.FromMinutes(config.AccessTokenMinutes);
        _clockSkew = TimeSpan.FromSeconds(config.ClockSkewSeconds);

        bool isDevelopment = environment.IsDevelopment();

        if (string.IsNullOrWhiteSpace(config.Issuer))
        {
            if (!isDevelopment)
            {
                throw new InvalidOperationException("Jwt:Issuer must be configured in non-Development environments.");
            }

            _issuer = "CourseReg.Dev";
        }
        else
        {
            _issuer = config.Issuer.Trim();
        }

        if (string.IsNullOrWhiteSpace(config.Audience))
        {
            if (!isDevelopment)
            {
                throw new InvalidOperationException("Jwt:Audience must be configured in non-Development environments.");
            }

            _audience = "CourseReg.Dev";
        }
        else
        {
            _audience = config.Audience.Trim();
        }

        try
        {
            if (config.ActiveSigningKey is null || !HasKeyMaterial(config.ActiveSigningKey))
            {
                if (!isDevelopment)
                {
                    throw new InvalidOperationException(
                        "Jwt:ActiveSigningKey (KeyId and PrivateKeyPemPath or PrivateKeyPemBase64) must be configured in non-Development environments.");
                }

                // Chỉ tạo khóa RSA tạm trong RAM ở môi trường Development khi chưa cấu hình khóa.
                RSA devRsa = RSA.Create(JwtOptions.MinimumRsaKeySizeBits);
                _ownedRsaKeys.Add(devRsa);
                _activeKeyId = $"dev-ephemeral-{Guid.NewGuid().ToString("N")[..8]}";
                _activeSigningKey = new RsaSecurityKey(devRsa) { KeyId = _activeKeyId };
                _verificationKeys[_activeKeyId] = CreatePublicSecurityKey(devRsa, _activeKeyId);
                LogEphemeralDevKey(logger, _activeKeyId, null);
            }
            else
            {
                if (string.IsNullOrWhiteSpace(config.ActiveSigningKey.KeyId))
                {
                    throw new InvalidOperationException("Jwt:ActiveSigningKey:KeyId must be configured.");
                }

                _activeKeyId = config.ActiveSigningKey.KeyId.Trim();
                RSA signingRsa = LoadRsaFromPemSource(
                    config.ActiveSigningKey.PrivateKeyPemPath,
                    config.ActiveSigningKey.PrivateKeyPemBase64,
                    "Jwt:ActiveSigningKey",
                    isPrivateKey: true);

                _ownedRsaKeys.Add(signingRsa);
                _activeSigningKey = new RsaSecurityKey(signingRsa) { KeyId = _activeKeyId };
                _verificationKeys[_activeKeyId] = CreatePublicSecurityKey(signingRsa, _activeKeyId);
            }

            _signingCredentials = new SigningCredentials(_activeSigningKey, SecurityAlgorithms.RsaSha256);

            // Nạp danh sách public key phục vụ xác minh token cũ khi xoay khóa.
            foreach (JwtVerificationKeyOptions verificationKey in config.VerificationKeys)
            {
                if (string.IsNullOrWhiteSpace(verificationKey.KeyId))
                {
                    throw new InvalidOperationException("Every entry in Jwt:VerificationKeys must specify KeyId.");
                }

                string keyId = verificationKey.KeyId.Trim();
                if (_verificationKeys.ContainsKey(keyId))
                {
                    throw new InvalidOperationException($"Duplicate JWT key ID '{keyId}' in configuration.");
                }

                RSA publicRsa = LoadRsaFromPemSource(
                    verificationKey.PublicKeyPemPath,
                    verificationKey.PublicKeyPemBase64,
                    $"Jwt:VerificationKeys[{keyId}]",
                    isPrivateKey: false);

                _ownedRsaKeys.Add(publicRsa);
                _verificationKeys[keyId] = new RsaSecurityKey(publicRsa) { KeyId = keyId };
            }
        }
        catch
        {
            Dispose();
            throw;
        }
    }

    public string ActiveKeyId => _activeKeyId;

    // Kiểm tra cấu hình JWT ngay lúc đăng ký DI để fail-fast sớm trước khi ứng dụng nhận request.
    public static void ValidateConfiguration(JwtOptions config, IHostEnvironment environment)
    {
        ArgumentNullException.ThrowIfNull(config);
        ArgumentNullException.ThrowIfNull(environment);

        if (config.AccessTokenMinutes is < 1 or > IdentityConstants.AccessTokenLifetimeMinutes)
        {
            throw new InvalidOperationException(
                $"Jwt:AccessTokenMinutes must be between 1 and {IdentityConstants.AccessTokenLifetimeMinutes} per ADR-05.");
        }

        if (config.ClockSkewSeconds is < 0 or > JwtOptions.MaxClockSkewSeconds)
        {
            throw new InvalidOperationException(
                $"Jwt:ClockSkewSeconds must be between 0 and {JwtOptions.MaxClockSkewSeconds}.");
        }

        bool isDevelopment = environment.IsDevelopment();

        if (!isDevelopment && string.IsNullOrWhiteSpace(config.Issuer))
        {
            throw new InvalidOperationException("Jwt:Issuer must be configured in non-Development environments.");
        }

        if (!isDevelopment && string.IsNullOrWhiteSpace(config.Audience))
        {
            throw new InvalidOperationException("Jwt:Audience must be configured in non-Development environments.");
        }

        if (config.ActiveSigningKey is null || !HasKeyMaterial(config.ActiveSigningKey))
        {
            if (!isDevelopment)
            {
                throw new InvalidOperationException(
                    "Jwt:ActiveSigningKey (KeyId and PrivateKeyPemPath or PrivateKeyPemBase64) must be configured in non-Development environments.");
            }

            return;
        }

        if (string.IsNullOrWhiteSpace(config.ActiveSigningKey.KeyId))
        {
            throw new InvalidOperationException("Jwt:ActiveSigningKey:KeyId must be configured.");
        }

        using RSA signingRsa = LoadRsaFromPemSource(
            config.ActiveSigningKey.PrivateKeyPemPath,
            config.ActiveSigningKey.PrivateKeyPemBase64,
            "Jwt:ActiveSigningKey",
            isPrivateKey: true);

        HashSet<string> keyIds = new(StringComparer.Ordinal) { config.ActiveSigningKey.KeyId.Trim() };
        foreach (JwtVerificationKeyOptions verificationKey in config.VerificationKeys)
        {
            if (string.IsNullOrWhiteSpace(verificationKey.KeyId))
            {
                throw new InvalidOperationException("Every entry in Jwt:VerificationKeys must specify KeyId.");
            }

            string keyId = verificationKey.KeyId.Trim();
            if (!keyIds.Add(keyId))
            {
                throw new InvalidOperationException($"Duplicate JWT key ID '{keyId}' in configuration.");
            }

            using RSA _ = LoadRsaFromPemSource(
                verificationKey.PublicKeyPemPath,
                verificationKey.PublicKeyPemBase64,
                $"Jwt:VerificationKeys[{keyId}]",
                isPrivateKey: false);
        }
    }

    internal IssuedAccessToken IssueAccessToken(Guid userId, Guid sessionId)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);

        DateTimeOffset nowUtc = _clock.UtcNow;
        DateTimeOffset expiresAtUtc = nowUtc.Add(_accessTokenLifetime);
        string tokenId = Guid.NewGuid().ToString("D");

        // Chỉ đưa sub, sid, jti và claim kỹ thuật vào JWT; không đưa role hay scope theo ADR-05.
        SecurityTokenDescriptor descriptor = new()
        {
            Issuer = _issuer,
            Audience = _audience,
            IssuedAt = nowUtc.UtcDateTime,
            NotBefore = nowUtc.UtcDateTime,
            Expires = expiresAtUtc.UtcDateTime,
            SigningCredentials = _signingCredentials,
            Claims = new Dictionary<string, object>(StringComparer.Ordinal)
            {
                [IdentityConstants.SubjectClaimType] = userId.ToString("D"),
                [IdentityConstants.SessionIdClaimType] = sessionId.ToString("D"),
                [IdentityConstants.TokenIdClaimType] = tokenId
            }
        };

        string token = _tokenHandler.CreateToken(descriptor);
        return new IssuedAccessToken(token, tokenId, expiresAtUtc);
    }

    // Áp dụng cùng bộ quy tắc xác minh (chữ ký RS256, issuer, audience, kid, hạn <=30s skew) cho cả JwtBearer middleware.
    public void ConfigureValidationParameters(TokenValidationParameters target)
    {
        ArgumentNullException.ThrowIfNull(target);
        ObjectDisposedException.ThrowIf(_disposed, this);

        target.ValidateIssuer = true;
        target.ValidIssuer = _issuer;
        target.ValidateAudience = true;
        target.ValidAudience = _audience;
        target.ValidateIssuerSigningKey = true;
        target.RequireSignedTokens = true;
        target.RequireExpirationTime = true;
        target.ValidateLifetime = true;
        target.ValidAlgorithms = ValidAlgorithms;
        target.ClockSkew = _clockSkew;
        target.NameClaimType = IdentityConstants.SubjectClaimType;
        target.IssuerSigningKeyResolver = ResolveSigningKeys;
        target.LifetimeValidator = ValidateLifetime;
        target.IssuerSigningKeys = _verificationKeys.Values.ToArray();
    }

    public OperationResult<ValidatedAccessToken> ValidateAccessToken(string token, string correlationId)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);

        if (string.IsNullOrWhiteSpace(token))
        {
            return OperationResult.Failure<ValidatedAccessToken>(
                IdentityErrorCodes.SessionInvalid,
                IdentityMessageKeys.SessionInvalid,
                correlationId);
        }

        TokenValidationParameters parameters = new();
        ConfigureValidationParameters(parameters);

        TokenValidationResult result = _tokenHandler.ValidateTokenAsync(token.Trim(), parameters)
            .GetAwaiter()
            .GetResult();

        if (!result.IsValid || result.SecurityToken is not JsonWebToken jwt)
        {
            return OperationResult.Failure<ValidatedAccessToken>(
                IdentityErrorCodes.SessionInvalid,
                IdentityMessageKeys.SessionInvalid,
                correlationId);
        }

        if (!jwt.TryGetPayloadValue(IdentityConstants.SubjectClaimType, out string? subValue) ||
            !Guid.TryParse(subValue, out Guid userId) ||
            userId == Guid.Empty)
        {
            return OperationResult.Failure<ValidatedAccessToken>(
                IdentityErrorCodes.SessionInvalid,
                IdentityMessageKeys.SessionInvalid,
                correlationId);
        }

        if (!jwt.TryGetPayloadValue(IdentityConstants.SessionIdClaimType, out string? sidValue) ||
            !Guid.TryParse(sidValue, out Guid sessionId) ||
            sessionId == Guid.Empty)
        {
            return OperationResult.Failure<ValidatedAccessToken>(
                IdentityErrorCodes.SessionInvalid,
                IdentityMessageKeys.SessionInvalid,
                correlationId);
        }

        if (!jwt.TryGetPayloadValue(IdentityConstants.TokenIdClaimType, out string? tokenId) ||
            string.IsNullOrWhiteSpace(tokenId))
        {
            return OperationResult.Failure<ValidatedAccessToken>(
                IdentityErrorCodes.SessionInvalid,
                IdentityMessageKeys.SessionInvalid,
                correlationId);
        }

        DateTimeOffset expiresAtUtc = new(DateTime.SpecifyKind(jwt.ValidTo, DateTimeKind.Utc));
        return OperationResult.Success(new ValidatedAccessToken(userId, sessionId, tokenId, expiresAtUtc));
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        foreach (RSA rsa in _ownedRsaKeys)
        {
            rsa.Dispose();
        }

        _ownedRsaKeys.Clear();
        _disposed = true;
    }

    private IEnumerable<SecurityKey> ResolveSigningKeys(
        string token,
        SecurityToken securityToken,
        string? kid,
        TokenValidationParameters validationParameters)
    {
        // Bắt buộc header kid phải tồn tại và khớp với một khóa xác minh đã đăng ký.
        if (string.IsNullOrWhiteSpace(kid))
        {
            return [];
        }

        return _verificationKeys.TryGetValue(kid, out SecurityKey? key) ? [key] : [];
    }

    private bool ValidateLifetime(
        DateTime? notBefore,
        DateTime? expires,
        SecurityToken securityToken,
        TokenValidationParameters validationParameters)
    {
        if (!expires.HasValue)
        {
            return false;
        }

        DateTimeOffset nowUtc = _clock.UtcNow;
        DateTimeOffset expiresUtc = new(DateTime.SpecifyKind(expires.Value, DateTimeKind.Utc));

        if (nowUtc >= expiresUtc.Add(_clockSkew))
        {
            return false;
        }

        if (notBefore.HasValue)
        {
            DateTimeOffset notBeforeUtc = new(DateTime.SpecifyKind(notBefore.Value, DateTimeKind.Utc));
            if (nowUtc < notBeforeUtc.Subtract(_clockSkew))
            {
                return false;
            }
        }

        return true;
    }

    private static bool HasKeyMaterial(JwtSigningKeyOptions keyOptions) =>
        !string.IsNullOrWhiteSpace(keyOptions.PrivateKeyPemPath) ||
        !string.IsNullOrWhiteSpace(keyOptions.PrivateKeyPemBase64);

    private static RsaSecurityKey CreatePublicSecurityKey(RSA privateRsa, string keyId)
    {
        RSAParameters publicParameters = privateRsa.ExportParameters(includePrivateParameters: false);
        return new RsaSecurityKey(publicParameters) { KeyId = keyId };
    }

    private static RSA LoadRsaFromPemSource(
        string? pemPath,
        string? pemBase64,
        string configLabel,
        bool isPrivateKey)
    {
        bool hasPath = !string.IsNullOrWhiteSpace(pemPath);
        bool hasBase64 = !string.IsNullOrWhiteSpace(pemBase64);

        if (hasPath == hasBase64)
        {
            throw new InvalidOperationException(
                $"'{configLabel}' must specify exactly one of PEM file path or Base64-encoded PEM.");
        }

        string pemContent;
        if (hasPath)
        {
            string fullPath = pemPath!.Trim();
            if (!File.Exists(fullPath))
            {
                throw new InvalidOperationException($"PEM file configured for '{configLabel}' was not found.");
            }

            pemContent = File.ReadAllText(fullPath, Encoding.UTF8);
        }
        else
        {
            try
            {
                byte[] decoded = Convert.FromBase64String(pemBase64!.Trim());
                pemContent = Encoding.UTF8.GetString(decoded);
            }
            catch (FormatException)
            {
                throw new InvalidOperationException($"Base64 PEM configured for '{configLabel}' is invalid.");
            }
        }

        RSA rsa = RSA.Create();
        try
        {
            rsa.ImportFromPem(pemContent);

            if (rsa.KeySize < JwtOptions.MinimumRsaKeySizeBits)
            {
                throw new InvalidOperationException(
                    $"RSA key for '{configLabel}' must be at least {JwtOptions.MinimumRsaKeySizeBits} bits.");
            }

            // Kiểm tra khóa ký thực sự có tham số private.
            if (isPrivateKey)
            {
                _ = rsa.ExportParameters(includePrivateParameters: true);
            }

            return rsa;
        }
        catch
        {
            rsa.Dispose();
            throw;
        }
    }
}
