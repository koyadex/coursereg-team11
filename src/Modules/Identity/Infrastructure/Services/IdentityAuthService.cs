using System.Data;
using CourseReg.Contracts.Common;
using CourseReg.Contracts.Identity;
using CourseReg.Modules.Identity.Domain;
using CourseReg.Modules.Identity.Infrastructure.Persistence;
using CourseReg.Modules.Identity.Infrastructure.Security;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.Logging;
using ModuleIdentityConstants = CourseReg.Contracts.Identity.IdentityConstants;

namespace CourseReg.Modules.Identity.Infrastructure.Services;

// Triển khai xác thực JWT/refresh, xoay vòng token có khóa hàng PostgreSQL và phát hiện replay thu hồi cả family.
internal sealed class IdentityAuthService : IIdentityAuthService
{
    private const string ReplayRevokeReason = "refresh_token_replay";
    private const string LogoutRevokeReason = "logout";

    private static readonly Action<ILogger, Guid, Guid, string, Exception?> LogReplayDetected =
        LoggerMessage.Define<Guid, Guid, string>(
            LogLevel.Warning,
            new EventId(2101, "RefreshTokenReplayDetected"),
            "Refresh token replay detected. Revoked entire session family {SessionId} for user {UserId}. CorrelationId={CorrelationId}");

    private static readonly Action<ILogger, Guid, int, string, Exception?> LogAllSessionsRevoked =
        LoggerMessage.Define<Guid, int, string>(
            LogLevel.Information,
            new EventId(2102, "AllUserSessionsRevoked"),
            "Revoked {RevokedCount} active session(s) for user {UserId}. CorrelationId={CorrelationId}");

    private static readonly UserAccount DummyUserForTiming =
        UserAccount.CreateForStudent(
            Guid.Parse("00000000-0000-0000-0000-000000000001"),
            "TIMING-DUMMY",
            "Timing Dummy",
            "$argon2id$v=19$m=65536,t=3,p=2$AAAAAAAAAAAAAAAAAAAAAA$AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA",
            DateTimeOffset.UnixEpoch);

    // Cache hash giả theo instance IPasswordHasher để tránh tính lại mỗi lần login sai tài khoản.
    private static readonly Lock DummyHashLock = new();
    private static IPasswordHasher<UserAccount>? s_dummyHashOwner;
    private static string? s_dummyPasswordHash;

    private readonly IdentityDbContext _dbContext;
    private readonly IPasswordHasher<UserAccount> _passwordHasher;
    private readonly PasswordHashingGate _hashingGate;
    private readonly JwtTokenService _jwtTokenService;
    private readonly IClock _clock;
    private readonly ILogger<IdentityAuthService> _logger;

    public IdentityAuthService(
        IdentityDbContext dbContext,
        IPasswordHasher<UserAccount> passwordHasher,
        PasswordHashingGate hashingGate,
        JwtTokenService jwtTokenService,
        IClock clock,
        ILogger<IdentityAuthService> logger)
    {
        _dbContext = dbContext;
        _passwordHasher = passwordHasher;
        _hashingGate = hashingGate;
        _jwtTokenService = jwtTokenService;
        _clock = clock;
        _logger = logger;
    }

    public async Task<OperationResult<AuthTokenPairResult>> AuthenticateAsync(
        string loginId,
        string password,
        string correlationId,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(loginId) || string.IsNullOrEmpty(password))
        {
            return OperationResult.Failure<AuthTokenPairResult>(
                IdentityErrorCodes.InvalidInput,
                IdentityMessageKeys.InvalidInput,
                correlationId);
        }

        if (loginId.Trim().Length > ModuleIdentityConstants.LoginIdMaxLength ||
            password.Length > ModuleIdentityConstants.PasswordMaxLength)
        {
            return OperationResult.Failure<AuthTokenPairResult>(
                IdentityErrorCodes.InvalidCredentials,
                IdentityMessageKeys.InvalidCredentials,
                correlationId);
        }

        string normalizedLogin = UserAccount.NormalizeLoginId(loginId);

        // Mật khẩu có thể vừa đổi hoặc vừa được rehash trong lúc băm; khi đó xác minh lại một lần với hash mới.
        const int maxAttempts = 2;
        for (int attempt = 0; attempt < maxAttempts; attempt++)
        {
            OperationResult<AuthTokenPairResult>? result =
                await TryAuthenticateAsync(normalizedLogin, password, correlationId, cancellationToken);
            if (result is not null)
            {
                return result;
            }
        }

        return GenericInvalidCredentials(correlationId);
    }

    // Trả về null khi password hash đã thay đổi so với hash vừa xác minh.
    private async Task<OperationResult<AuthTokenPairResult>?> TryAuthenticateAsync(
        string normalizedLogin,
        string password,
        string correlationId,
        CancellationToken cancellationToken)
    {
        UserAccount? accountSnapshot = await _dbContext.UserAccounts
            .AsNoTracking()
            .SingleOrDefaultAsync(x => x.NormalizedLoginId == normalizedLogin, cancellationToken);

        string? upgradedPasswordHash = null;

        if (!await _hashingGate.TryEnterAsync(cancellationToken))
        {
            return OperationResult.Failure<AuthTokenPairResult>(
                IdentityErrorCodes.AuthenticationBusy,
                IdentityMessageKeys.AuthenticationBusy,
                correlationId);
        }

        try
        {
            if (accountSnapshot is null)
            {
                // Thực hiện kiểm tra Argon2id giả để giữ độ trễ tương đồng, tránh dò tìm sự tồn tại tài khoản.
                string dummyHash = GetOrCreateDummyPasswordHash();
                _ = _passwordHasher.VerifyHashedPassword(DummyUserForTiming, dummyHash, password);
                return GenericInvalidCredentials(correlationId);
            }

            PasswordVerificationResult verification =
                _passwordHasher.VerifyHashedPassword(accountSnapshot, accountSnapshot.PasswordHash, password);

            if (verification == PasswordVerificationResult.Failed || accountSnapshot.IsLocked)
            {
                return GenericInvalidCredentials(correlationId);
            }

            // Nếu cần rehash theo tham số mới, tính hash trước khi mở transaction để không giữ row lock lâu.
            if (verification == PasswordVerificationResult.SuccessRehashNeeded)
            {
                upgradedPasswordHash = _passwordHasher.HashPassword(accountSnapshot, password);
            }
        }
        finally
        {
            _hashingGate.Release();
        }

        DateTimeOffset nowUtc = _clock.UtcNow;
        (string rawRefreshToken, string refreshTokenDigest) = RefreshTokenCrypto.GeneratePair();

        await using IDbContextTransaction transaction =
            await _dbContext.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted, cancellationToken);

        _dbContext.ChangeTracker.Clear();

        // Khóa hàng user_account để đóng cửa sổ tranh chấp nếu Admin khóa tài khoản đồng thời lúc đăng nhập.
        Guid? lockedUserId = await LockUserRowAsync(accountSnapshot.Id, cancellationToken);
        if (lockedUserId is null)
        {
            await transaction.RollbackAsync(cancellationToken);
            return GenericInvalidCredentials(correlationId);
        }

        UserAccount? user = await _dbContext.UserAccounts
            .SingleOrDefaultAsync(x => x.Id == accountSnapshot.Id, cancellationToken);

        if (user is null || user.IsLocked)
        {
            await transaction.RollbackAsync(cancellationToken);
            return GenericInvalidCredentials(correlationId);
        }

        if (!string.Equals(user.PasswordHash, accountSnapshot.PasswordHash, StringComparison.Ordinal))
        {
            await transaction.RollbackAsync(cancellationToken);
            return null;
        }

        AuthenticatedUserView? userView = await BuildUserViewAsync(user, cancellationToken);
        if (userView is null)
        {
            await transaction.RollbackAsync(cancellationToken);
            return GenericInvalidCredentials(correlationId);
        }

        if (upgradedPasswordHash is not null)
        {
            user.UpdatePasswordHash(upgradedPasswordHash, nowUtc);
        }

        AuthSession session = AuthSession.Create(
            Guid.NewGuid(),
            user.Id,
            nowUtc,
            ModuleIdentityConstants.RefreshTokenIdleLifetime,
            ModuleIdentityConstants.RefreshTokenAbsoluteLifetime);

        RefreshToken refreshEntity = RefreshToken.Create(
            Guid.NewGuid(),
            session.Id,
            refreshTokenDigest,
            nowUtc,
            session.IdleExpiresAtUtc);

        _dbContext.AuthSessions.Add(session);
        _dbContext.RefreshTokens.Add(refreshEntity);

        await _dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        IssuedAccessToken accessToken = _jwtTokenService.IssueAccessToken(user.Id, session.Id);

        return OperationResult.Success(new AuthTokenPairResult(
            accessToken.Token,
            accessToken.ExpiresAtUtc,
            rawRefreshToken,
            session.IdleExpiresAtUtc,
            session.AbsoluteExpiresAtUtc,
            session.Id,
            userView));
    }

    public async Task<OperationResult<AuthTokenPairResult>> RefreshAsync(
        string refreshToken,
        string correlationId,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(refreshToken))
        {
            return OperationResult.Failure<AuthTokenPairResult>(
                IdentityErrorCodes.InvalidRefreshToken,
                IdentityMessageKeys.InvalidRefreshToken,
                correlationId);
        }

        string tokenDigest = RefreshTokenCrypto.ComputeSha256Hex(refreshToken.Trim());
        RefreshSessionInfo? lookup = await FindSessionByDigestAsync(tokenDigest, cancellationToken);

        if (lookup is null)
        {
            return GenericInvalidRefresh(correlationId);
        }

        DateTimeOffset nowUtc = _clock.UtcNow;

        await using IDbContextTransaction transaction =
            await _dbContext.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted, cancellationToken);

        _dbContext.ChangeTracker.Clear();

        // Thứ tự khóa cố định: user_account -> auth_session -> refresh_token để tránh deadlock với logout/revoke.
        Guid? lockedUserId = await LockUserRowAsync(lookup.UserId, cancellationToken);
        if (lockedUserId is null)
        {
            await transaction.RollbackAsync(cancellationToken);
            return GenericInvalidRefresh(correlationId);
        }

        Guid? lockedSessionId = await LockSessionRowAsync(lookup.SessionId, cancellationToken);
        if (lockedSessionId is null)
        {
            await transaction.RollbackAsync(cancellationToken);
            return GenericInvalidRefresh(correlationId);
        }

        Guid? lockedTokenId = await LockRefreshTokenRowByDigestAsync(tokenDigest, cancellationToken);
        if (lockedTokenId is null)
        {
            await transaction.RollbackAsync(cancellationToken);
            return GenericInvalidRefresh(correlationId);
        }

        UserAccount? user = await _dbContext.UserAccounts
            .SingleOrDefaultAsync(x => x.Id == lookup.UserId, cancellationToken);
        AuthSession? session = await _dbContext.AuthSessions
            .SingleOrDefaultAsync(x => x.Id == lookup.SessionId, cancellationToken);
        RefreshToken? currentToken = await _dbContext.RefreshTokens
            .SingleOrDefaultAsync(x => x.TokenDigest == tokenDigest, cancellationToken);

        if (user is null || session is null || currentToken is null)
        {
            await transaction.RollbackAsync(cancellationToken);
            return GenericInvalidRefresh(correlationId);
        }

        // Phát hiện replay: nếu token đã tiêu thụ bị gửi lại -> thu hồi CẢ FAMILY và COMMIT ngay trước khi trả lỗi.
        if (currentToken.IsConsumed)
        {
            bool newlyRevoked = session.RevokeFamily(nowUtc, ReplayRevokeReason);
            if (newlyRevoked)
            {
                await _dbContext.SaveChangesAsync(cancellationToken);
            }

            await transaction.CommitAsync(cancellationToken);
            LogReplayDetected(_logger, session.Id, user.Id, correlationId, null);
            return GenericInvalidRefresh(correlationId);
        }

        if (user.IsLocked || !session.IsActiveAt(nowUtc) || nowUtc >= currentToken.ExpiresAtUtc)
        {
            await transaction.RollbackAsync(cancellationToken);
            return GenericInvalidRefresh(correlationId);
        }

        AuthenticatedUserView? userView = await BuildUserViewAsync(user, cancellationToken);
        if (userView is null)
        {
            await transaction.RollbackAsync(cancellationToken);
            return GenericInvalidRefresh(correlationId);
        }

        (string newRawRefreshToken, string newRefreshDigest) = RefreshTokenCrypto.GeneratePair();

        RefreshToken nextToken = session.ConsumeAndRotate(
            currentToken,
            Guid.NewGuid(),
            newRefreshDigest,
            nowUtc,
            ModuleIdentityConstants.RefreshTokenIdleLifetime);

        _dbContext.RefreshTokens.Add(nextToken);

        await _dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        IssuedAccessToken accessToken = _jwtTokenService.IssueAccessToken(user.Id, session.Id);

        return OperationResult.Success(new AuthTokenPairResult(
            accessToken.Token,
            accessToken.ExpiresAtUtc,
            newRawRefreshToken,
            session.IdleExpiresAtUtc,
            session.AbsoluteExpiresAtUtc,
            session.Id,
            userView));
    }

    public async Task<RefreshSessionInfo?> FindRefreshSessionAsync(
        string refreshToken,
        CancellationToken cancellationToken = default) =>
        string.IsNullOrWhiteSpace(refreshToken)
            ? null
            : await FindSessionByDigestAsync(
                RefreshTokenCrypto.ComputeSha256Hex(refreshToken.Trim()),
                cancellationToken);

    public async Task<OperationResult> LogoutAsync(
        Guid sessionId,
        string correlationId,
        CancellationToken cancellationToken = default)
    {
        if (sessionId == Guid.Empty)
        {
            return OperationResult.Failure(
                IdentityErrorCodes.SessionInvalid,
                IdentityMessageKeys.SessionInvalid,
                correlationId);
        }

        Guid? userId = await _dbContext.AuthSessions
            .AsNoTracking()
            .Where(x => x.Id == sessionId)
            .Select(x => (Guid?)x.UserId)
            .SingleOrDefaultAsync(cancellationToken);

        if (userId is null)
        {
            return OperationResult.Failure(
                IdentityErrorCodes.SessionInvalid,
                IdentityMessageKeys.SessionInvalid,
                correlationId);
        }

        DateTimeOffset nowUtc = _clock.UtcNow;

        await using IDbContextTransaction transaction =
            await _dbContext.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted, cancellationToken);

        _dbContext.ChangeTracker.Clear();

        _ = await LockUserRowAsync(userId.Value, cancellationToken);
        _ = await LockSessionRowAsync(sessionId, cancellationToken);

        AuthSession? session = await _dbContext.AuthSessions
            .SingleOrDefaultAsync(x => x.Id == sessionId, cancellationToken);

        if (session is null)
        {
            await transaction.RollbackAsync(cancellationToken);
            return OperationResult.Failure(
                IdentityErrorCodes.SessionInvalid,
                IdentityMessageKeys.SessionInvalid,
                correlationId);
        }

        if (session.RevokeFamily(nowUtc, LogoutRevokeReason))
        {
            await _dbContext.SaveChangesAsync(cancellationToken);
        }

        await transaction.CommitAsync(cancellationToken);
        return OperationResult.Success();
    }

    public async Task<OperationResult<int>> RevokeAllSessionsAsync(
        Guid userId,
        string reason,
        string correlationId,
        CancellationToken cancellationToken = default)
    {
        if (userId == Guid.Empty || string.IsNullOrWhiteSpace(reason))
        {
            return OperationResult.Failure<int>(
                IdentityErrorCodes.InvalidInput,
                IdentityMessageKeys.InvalidInput,
                correlationId);
        }

        DateTimeOffset nowUtc = _clock.UtcNow;

        await using IDbContextTransaction transaction =
            await _dbContext.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted, cancellationToken);

        _dbContext.ChangeTracker.Clear();

        Guid? lockedUserId = await LockUserRowAsync(userId, cancellationToken);
        if (lockedUserId is null)
        {
            await transaction.RollbackAsync(cancellationToken);
            return OperationResult.Failure<int>(
                IdentityErrorCodes.AccountNotFound,
                IdentityMessageKeys.AccountNotFound,
                correlationId);
        }

        // Khóa toàn bộ các phiên chưa thu hồi theo thứ tự session_id để tránh deadlock.
        _ = await _dbContext.Database
            .SqlQuery<Guid>($"SELECT session_id AS \"Value\" FROM auth_session WHERE user_id = {userId} AND revoked_at_utc IS NULL ORDER BY session_id FOR UPDATE")
            .ToListAsync(cancellationToken);

        List<AuthSession> activeSessions = await _dbContext.AuthSessions
            .Where(x => x.UserId == userId && x.RevokedAtUtc == null)
            .ToListAsync(cancellationToken);

        int revokedCount = 0;
        foreach (AuthSession session in activeSessions)
        {
            if (session.RevokeFamily(nowUtc, reason))
            {
                revokedCount++;
            }
        }

        if (revokedCount > 0)
        {
            await _dbContext.SaveChangesAsync(cancellationToken);
        }

        await transaction.CommitAsync(cancellationToken);
        LogAllSessionsRevoked(_logger, userId, revokedCount, correlationId, null);
        return OperationResult.Success(revokedCount);
    }

    private Task<RefreshSessionInfo?> FindSessionByDigestAsync(string tokenDigest, CancellationToken cancellationToken) =>
        (from token in _dbContext.RefreshTokens.AsNoTracking()
         join authSession in _dbContext.AuthSessions.AsNoTracking()
             on token.SessionId equals authSession.Id
         where token.TokenDigest == tokenDigest
         select new RefreshSessionInfo(token.SessionId, authSession.UserId))
        .SingleOrDefaultAsync(cancellationToken);

    private async Task<Guid?> LockUserRowAsync(Guid userId, CancellationToken cancellationToken)
    {
        List<Guid> ids = await _dbContext.Database
            .SqlQuery<Guid>($"SELECT user_id AS \"Value\" FROM user_account WHERE user_id = {userId} FOR UPDATE")
            .ToListAsync(cancellationToken);

        return ids.Count > 0 ? ids[0] : null;
    }

    private async Task<Guid?> LockSessionRowAsync(Guid sessionId, CancellationToken cancellationToken)
    {
        List<Guid> ids = await _dbContext.Database
            .SqlQuery<Guid>($"SELECT session_id AS \"Value\" FROM auth_session WHERE session_id = {sessionId} FOR UPDATE")
            .ToListAsync(cancellationToken);

        return ids.Count > 0 ? ids[0] : null;
    }

    private async Task<Guid?> LockRefreshTokenRowByDigestAsync(string tokenDigest, CancellationToken cancellationToken)
    {
        // Ép kiểu tham số về character(64); nếu để text, PostgreSQL ép kiểu cột và bỏ qua unique index.
        List<Guid> ids = await _dbContext.Database
            .SqlQuery<Guid>($"SELECT refresh_token_id AS \"Value\" FROM refresh_token WHERE token_digest = CAST({tokenDigest} AS character(64)) FOR UPDATE")
            .ToListAsync(cancellationToken);

        return ids.Count > 0 ? ids[0] : null;
    }

    private async Task<AuthenticatedUserView?> BuildUserViewAsync(
        UserAccount user,
        CancellationToken cancellationToken)
    {
        if (user.Role == ActorRole.Student)
        {
            StudentAccount? student = await _dbContext.StudentAccounts
                .AsNoTracking()
                .SingleOrDefaultAsync(x => x.Id == user.Id, cancellationToken);

            return student is null
                ? null
                : new AuthenticatedUserView(user.Id, student.StudentCode, user.FullName, ActorRole.Student, student.FacultyId);
        }

        AdminAccount? admin = await _dbContext.AdminAccounts
            .AsNoTracking()
            .SingleOrDefaultAsync(x => x.Id == user.Id, cancellationToken);

        if (admin is null)
        {
            return null;
        }

        return new AuthenticatedUserView(user.Id, admin.LoginId, user.FullName, admin.Role, admin.FacultyId);
    }

    private string GetOrCreateDummyPasswordHash()
    {
        if (s_dummyPasswordHash is not null && ReferenceEquals(s_dummyHashOwner, _passwordHasher))
        {
            return s_dummyPasswordHash;
        }

        lock (DummyHashLock)
        {
            if (s_dummyPasswordHash is null || !ReferenceEquals(s_dummyHashOwner, _passwordHasher))
            {
                s_dummyPasswordHash = _passwordHasher.HashPassword(DummyUserForTiming, "CourseReg-Dummy-Timing-Value-Only");
                s_dummyHashOwner = _passwordHasher;
            }

            return s_dummyPasswordHash;
        }
    }

    private static OperationResult<AuthTokenPairResult> GenericInvalidCredentials(string correlationId) =>
        OperationResult.Failure<AuthTokenPairResult>(
            IdentityErrorCodes.InvalidCredentials,
            IdentityMessageKeys.InvalidCredentials,
            correlationId);

    private static OperationResult<AuthTokenPairResult> GenericInvalidRefresh(string correlationId) =>
        OperationResult.Failure<AuthTokenPairResult>(
            IdentityErrorCodes.InvalidRefreshToken,
            IdentityMessageKeys.InvalidRefreshToken,
            correlationId);
}
