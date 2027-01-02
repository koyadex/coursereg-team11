namespace CourseReg.Modules.Identity.Domain;

// Bản ghi digest SHA-256 của refresh token opaque; giữ lại sau khi tiêu thụ để phát hiện replay trong cùng family.
public sealed class RefreshToken
{
    public const int Sha256HexLength = 64;

    private RefreshToken()
    {
        TokenDigest = string.Empty;
    }

    private RefreshToken(
        Guid id,
        Guid sessionId,
        string tokenDigest,
        DateTimeOffset issuedAtUtc,
        DateTimeOffset expiresAtUtc)
    {
        Id = id;
        SessionId = sessionId;
        TokenDigest = tokenDigest;
        IssuedAtUtc = issuedAtUtc;
        ExpiresAtUtc = expiresAtUtc;
    }

    public Guid Id { get; private set; }

    public Guid SessionId { get; private set; }

    // Chỉ lưu hex digest SHA-256 (64 ký tự chữ thường); không bao giờ lưu raw refresh token.
    public string TokenDigest { get; private set; }

    public DateTimeOffset IssuedAtUtc { get; private set; }

    public DateTimeOffset ExpiresAtUtc { get; private set; }

    public DateTimeOffset? ConsumedAtUtc { get; private set; }

    public Guid? ReplacedByTokenId { get; private set; }

    public bool IsConsumed => ConsumedAtUtc.HasValue;

    public static RefreshToken Create(
        Guid tokenId,
        Guid sessionId,
        string tokenDigest,
        DateTimeOffset issuedAtUtc,
        DateTimeOffset expiresAtUtc)
    {
        if (tokenId == Guid.Empty)
        {
            throw new IdentityDomainException("Refresh token ID cannot be empty.");
        }

        if (sessionId == Guid.Empty)
        {
            throw new IdentityDomainException("Session ID cannot be empty.");
        }

        ValidateDigest(tokenDigest);

        if (expiresAtUtc <= issuedAtUtc)
        {
            throw new IdentityDomainException("Refresh token expiration must be later than issued timestamp.");
        }

        return new RefreshToken(tokenId, sessionId, tokenDigest, issuedAtUtc, expiresAtUtc);
    }

    public void Consume(DateTimeOffset nowUtc, Guid? replacedByTokenId)
    {
        if (ConsumedAtUtc.HasValue)
        {
            throw new IdentityDomainException("Refresh token has already been consumed.");
        }

        if (replacedByTokenId == Guid.Empty)
        {
            throw new IdentityDomainException("Replacement token ID cannot be empty when provided.");
        }

        ConsumedAtUtc = nowUtc;
        ReplacedByTokenId = replacedByTokenId;
    }

    public static void ValidateDigest(string tokenDigest)
    {
        if (string.IsNullOrWhiteSpace(tokenDigest) || tokenDigest.Length != Sha256HexLength)
        {
            throw new IdentityDomainException("Refresh token digest must be a 64-character lowercase SHA-256 hex string.");
        }

        foreach (char ch in tokenDigest)
        {
            bool isLowerHex = (ch >= '0' && ch <= '9') || (ch >= 'a' && ch <= 'f');
            if (!isLowerHex)
            {
                throw new IdentityDomainException("Refresh token digest must contain only lowercase hexadecimal characters.");
            }
        }
    }
}
