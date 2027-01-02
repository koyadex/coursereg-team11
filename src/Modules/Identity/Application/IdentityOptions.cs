using CourseReg.Contracts.Identity;

namespace CourseReg.Modules.Identity.Application;

// Cấu hình Argon2id chuẩn theo ADR-16 (baseline: 65536 KiB / 3 iterations / 2 parallelism).
public sealed class Argon2idOptions
{
    public const string SectionName = "Argon2id";
    public const int BaselineMemorySizeKiB = 65536;
    public const int BaselineIterations = 3;
    public const int BaselineDegreeOfParallelism = 2;
    public const int MinimumSaltSizeBytes = 16;
    public const int MinimumHashSizeBytes = 32;

    public int MemorySize { get; set; } = BaselineMemorySizeKiB;

    public int Iterations { get; set; } = BaselineIterations;

    public int DegreeOfParallelism { get; set; } = BaselineDegreeOfParallelism;

    public int SaltSizeBytes { get; set; } = MinimumSaltSizeBytes;

    public int HashSizeBytes { get; set; } = MinimumHashSizeBytes;

    // Bộ nhớ đỉnh cho băm mật khẩu xấp xỉ MaxConcurrentHashes * MemorySize; điều chỉnh theo giới hạn RAM của container.
    public int MaxConcurrentHashes { get; set; } = 4;

    public int MaxQueuedHashes { get; set; } = 100;

    public void Validate()
    {
        if (MemorySize < BaselineMemorySizeKiB)
        {
            throw new InvalidOperationException(
                $"Argon2id MemorySize must be at least {BaselineMemorySizeKiB} KiB per ADR-16.");
        }

        if (Iterations < BaselineIterations)
        {
            throw new InvalidOperationException(
                $"Argon2id Iterations must be at least {BaselineIterations} per ADR-16.");
        }

        if (DegreeOfParallelism < BaselineDegreeOfParallelism)
        {
            throw new InvalidOperationException(
                $"Argon2id DegreeOfParallelism must be at least {BaselineDegreeOfParallelism} per ADR-16.");
        }

        if (MaxConcurrentHashes < 1 || MaxQueuedHashes < 0)
        {
            throw new InvalidOperationException(
                "Argon2id MaxConcurrentHashes must be positive and MaxQueuedHashes must not be negative.");
        }

        if (SaltSizeBytes < MinimumSaltSizeBytes)
        {
            throw new InvalidOperationException(
                $"Argon2id SaltSizeBytes must be at least {MinimumSaltSizeBytes}.");
        }

        if (HashSizeBytes < MinimumHashSizeBytes)
        {
            throw new InvalidOperationException(
                $"Argon2id HashSizeBytes must be at least {MinimumHashSizeBytes}.");
        }
    }
}

// Cấu hình ký và xác minh JWT RS256 có hỗ trợ xoay khóa theo kid (ADR-05).
public sealed class JwtOptions
{
    public const string SectionName = "Jwt";
    public const int MaxClockSkewSeconds = 30;
    public const int MinimumRsaKeySizeBits = 2048;

    public string Issuer { get; set; } = string.Empty;

    public string Audience { get; set; } = string.Empty;

    public int AccessTokenMinutes { get; set; } = IdentityConstants.AccessTokenLifetimeMinutes;

    public int ClockSkewSeconds { get; set; } = MaxClockSkewSeconds;

    public JwtSigningKeyOptions? ActiveSigningKey { get; set; }

    public List<JwtVerificationKeyOptions> VerificationKeys { get; set; } = [];
}

// Khóa ký RSA private (chỉ cấu hình từ đường dẫn PEM ngoài image hoặc biến môi trường Base64).
public sealed class JwtSigningKeyOptions
{
    public string KeyId { get; set; } = string.Empty;

    public string? PrivateKeyPemPath { get; set; }

    public string? PrivateKeyPemBase64 { get; set; }
}

// Khóa xác minh RSA public dùng giữ lại khóa cũ trong quá trình xoay khóa đến hết hạn access JWT.
public sealed class JwtVerificationKeyOptions
{
    public string KeyId { get; set; } = string.Empty;

    public string? PublicKeyPemPath { get; set; }

    public string? PublicKeyPemBase64 { get; set; }
}
