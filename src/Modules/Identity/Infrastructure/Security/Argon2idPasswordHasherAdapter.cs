using System.Security.Cryptography;
using System.Text;
using CourseReg.Modules.Identity.Application;
using Konscious.Security.Cryptography;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;

namespace CourseReg.Modules.Identity.Infrastructure.Security;

// Adapter bọc thư viện Konscious.Security.Cryptography.Argon2 sau IPasswordHasher<TUser> theo ADR-16.
public sealed class Argon2idPasswordHasherAdapter<TUser> : IPasswordHasher<TUser>
    where TUser : class
{
    private const int Argon2Version = 19;
    private const int MinParsedMemoryKiB = 1024;
    private const int MaxParsedMemoryKiB = 1048576;
    private const int MinParsedIterations = 1;
    private const int MaxParsedIterations = 20;
    private const int MinParsedParallelism = 1;
    private const int MaxParsedParallelism = 16;
    private const int MinParsedSaltBytes = 8;
    private const int MaxParsedSaltBytes = 64;
    private const int MinParsedHashBytes = 16;
    private const int MaxParsedHashBytes = 128;

    private readonly Argon2idOptions _options;

    public Argon2idPasswordHasherAdapter(IOptions<Argon2idOptions> options)
    {
        ArgumentNullException.ThrowIfNull(options);
        _options = options.Value;
        _options.Validate();
    }

    public string HashPassword(TUser user, string password)
    {
        ArgumentNullException.ThrowIfNull(user);
        ArgumentException.ThrowIfNullOrEmpty(password);

        byte[] salt = RandomNumberGenerator.GetBytes(_options.SaltSizeBytes);
        byte[] hash = ComputeArgon2idHash(
            password,
            salt,
            _options.MemorySize,
            _options.Iterations,
            _options.DegreeOfParallelism,
            _options.HashSizeBytes);

        // Lưu chuẩn PHC không padding để tự mô tả phiên bản và tham số băm.
        string saltBase64 = EncodeBase64NoPadding(salt);
        string hashBase64 = EncodeBase64NoPadding(hash);

        return $"$argon2id$v={Argon2Version}$m={_options.MemorySize},t={_options.Iterations},p={_options.DegreeOfParallelism}${saltBase64}${hashBase64}";
    }

    public PasswordVerificationResult VerifyHashedPassword(
        TUser user,
        string hashedPassword,
        string providedPassword)
    {
        ArgumentNullException.ThrowIfNull(user);

        if (string.IsNullOrEmpty(hashedPassword) || string.IsNullOrEmpty(providedPassword))
        {
            return PasswordVerificationResult.Failed;
        }

        if (!TryParsePhcHash(hashedPassword, out ParsedPhcHash? parsed) || parsed is null)
        {
            return PasswordVerificationResult.Failed;
        }

        byte[] computedHash = ComputeArgon2idHash(
            providedPassword,
            parsed.Salt,
            parsed.MemorySizeKiB,
            parsed.Iterations,
            parsed.DegreeOfParallelism,
            parsed.Hash.Length);

        bool matched = CryptographicOperations.FixedTimeEquals(parsed.Hash, computedHash);
        CryptographicOperations.ZeroMemory(computedHash);

        if (!matched)
        {
            return PasswordVerificationResult.Failed;
        }

        // Báo SuccessRehashNeeded khi tham số cũ khác cấu hình hiện hành để nâng cấp hash khi đăng nhập thành công.
        bool needsRehash =
            parsed.MemorySizeKiB != _options.MemorySize ||
            parsed.Iterations != _options.Iterations ||
            parsed.DegreeOfParallelism != _options.DegreeOfParallelism ||
            parsed.Hash.Length != _options.HashSizeBytes ||
            parsed.Salt.Length != _options.SaltSizeBytes;

        return needsRehash
            ? PasswordVerificationResult.SuccessRehashNeeded
            : PasswordVerificationResult.Success;
    }

    private static byte[] ComputeArgon2idHash(
        string password,
        byte[] salt,
        int memorySizeKiB,
        int iterations,
        int degreeOfParallelism,
        int hashSizeBytes)
    {
        byte[] passwordBytes = Encoding.UTF8.GetBytes(password);
        try
        {
            using Argon2id argon2 = new(passwordBytes)
            {
                Salt = salt,
                MemorySize = memorySizeKiB,
                Iterations = iterations,
                DegreeOfParallelism = degreeOfParallelism
            };

            return argon2.GetBytes(hashSizeBytes);
        }
        finally
        {
            CryptographicOperations.ZeroMemory(passwordBytes);
        }
    }

    private static bool TryParsePhcHash(string phcString, out ParsedPhcHash? parsed)
    {
        parsed = null;

        // Định dạng chuẩn: $argon2id$v=19$m=<M>,t=<T>,p=<P>$<salt>$<hash>
        string[] parts = phcString.Split('$');
        if (parts.Length != 6 || parts[0].Length != 0)
        {
            return false;
        }

        if (!string.Equals(parts[1], "argon2id", StringComparison.Ordinal))
        {
            return false;
        }

        if (!string.Equals(parts[2], $"v={Argon2Version}", StringComparison.Ordinal))
        {
            return false;
        }

        if (!TryParseParameters(parts[3], out int memoryKiB, out int iterations, out int parallelism))
        {
            return false;
        }

        if (!TryDecodeBase64Flexible(parts[4], out byte[] salt) ||
            salt.Length < MinParsedSaltBytes ||
            salt.Length > MaxParsedSaltBytes)
        {
            return false;
        }

        if (!TryDecodeBase64Flexible(parts[5], out byte[] hash) ||
            hash.Length < MinParsedHashBytes ||
            hash.Length > MaxParsedHashBytes)
        {
            return false;
        }

        parsed = new ParsedPhcHash(memoryKiB, iterations, parallelism, salt, hash);
        return true;
    }

    private static bool TryParseParameters(string segment, out int memoryKiB, out int iterations, out int parallelism)
    {
        memoryKiB = 0;
        iterations = 0;
        parallelism = 0;

        string[] items = segment.Split(',');
        if (items.Length != 3)
        {
            return false;
        }

        if (!TryParsePositiveParam(items[0], "m=", MinParsedMemoryKiB, MaxParsedMemoryKiB, out memoryKiB) ||
            !TryParsePositiveParam(items[1], "t=", MinParsedIterations, MaxParsedIterations, out iterations) ||
            !TryParsePositiveParam(items[2], "p=", MinParsedParallelism, MaxParsedParallelism, out parallelism))
        {
            return false;
        }

        return true;
    }

    private static bool TryParsePositiveParam(string item, string prefix, int min, int max, out int value)
    {
        value = 0;
        if (!item.StartsWith(prefix, StringComparison.Ordinal))
        {
            return false;
        }

        ReadOnlySpan<char> numericSpan = item.AsSpan(prefix.Length);
        return int.TryParse(numericSpan, out value) && value >= min && value <= max;
    }

    private static string EncodeBase64NoPadding(byte[] bytes) =>
        Convert.ToBase64String(bytes).TrimEnd('=');

    private static bool TryDecodeBase64Flexible(string input, out byte[] bytes)
    {
        bytes = [];
        if (string.IsNullOrEmpty(input))
        {
            return false;
        }

        int remainder = input.Length % 4;
        string padded = remainder switch
        {
            0 => input,
            2 => input + "==",
            3 => input + "=",
            _ => string.Empty
        };

        if (padded.Length == 0)
        {
            return false;
        }

        try
        {
            bytes = Convert.FromBase64String(padded);
            return true;
        }
        catch (FormatException)
        {
            return false;
        }
    }

    private sealed record ParsedPhcHash(
        int MemorySizeKiB,
        int Iterations,
        int DegreeOfParallelism,
        byte[] Salt,
        byte[] Hash);
}
