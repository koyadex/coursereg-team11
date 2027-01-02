using System.Buffers.Text;
using System.Security.Cryptography;
using System.Text;
using CourseReg.Contracts.Identity;

namespace CourseReg.Modules.Identity.Infrastructure.Security;

// Sinh refresh token ngẫu nhiên >= 256 bit (Base64Url) và băm SHA-256 hex chữ thường để lưu DB.
internal static class RefreshTokenCrypto
{
    public static (string RawToken, string TokenDigest) GeneratePair()
    {
        byte[] randomBytes = RandomNumberGenerator.GetBytes(IdentityConstants.RefreshTokenEntropyBytes);
        string rawToken = Base64Url.EncodeToString(randomBytes);
        string digest = ComputeSha256Hex(rawToken);
        return (rawToken, digest);
    }

    public static string ComputeSha256Hex(string rawToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(rawToken);

        byte[] utf8Bytes = Encoding.UTF8.GetBytes(rawToken);
        byte[] hashBytes = SHA256.HashData(utf8Bytes);
        return Convert.ToHexStringLower(hashBytes);
    }
}
