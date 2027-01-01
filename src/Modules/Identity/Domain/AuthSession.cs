using CourseReg.Contracts.Identity;

namespace CourseReg.Modules.Identity.Domain;

// Phiên đăng nhập đồng thời là refresh token family theo ADR-05 (idle 7 ngày, absolute 30 ngày, thu hồi khi logout/lock/replay).
public sealed class AuthSession
{
    private readonly List<RefreshToken> _refreshTokens = [];

    private AuthSession()
    {
    }

    private AuthSession(
        Guid id,
        Guid userId,
        DateTimeOffset createdAtUtc,
        DateTimeOffset idleExpiresAtUtc,
        DateTimeOffset absoluteExpiresAtUtc)
    {
        Id = id;
        UserId = userId;
        CreatedAtUtc = createdAtUtc;
        LastUsedAtUtc = createdAtUtc;
        IdleExpiresAtUtc = idleExpiresAtUtc;
        AbsoluteExpiresAtUtc = absoluteExpiresAtUtc;
    }

    public Guid Id { get; private set; }

    public Guid UserId { get; private set; }

    public DateTimeOffset CreatedAtUtc { get; private set; }

    public DateTimeOffset LastUsedAtUtc { get; private set; }

    public DateTimeOffset IdleExpiresAtUtc { get; private set; }

    public DateTimeOffset AbsoluteExpiresAtUtc { get; private set; }

    public DateTimeOffset? RevokedAtUtc { get; private set; }

    public string? RevokedReason { get; private set; }

    public IReadOnlyCollection<RefreshToken> RefreshTokens => _refreshTokens.AsReadOnly();

    public static AuthSession Create(
        Guid sessionId,
        Guid userId,
        DateTimeOffset nowUtc,
        TimeSpan idleLifetime,
        TimeSpan absoluteLifetime)
    {
        if (sessionId == Guid.Empty)
        {
            throw new IdentityDomainException("Session ID cannot be empty.");
        }

        if (userId == Guid.Empty)
        {
            throw new IdentityDomainException("User ID cannot be empty.");
        }

        if (idleLifetime <= TimeSpan.Zero)
        {
            throw new IdentityDomainException("Idle lifetime must be positive.");
        }

        if (absoluteLifetime <= TimeSpan.Zero)
        {
            throw new IdentityDomainException("Absolute lifetime must be positive.");
        }

        DateTimeOffset absoluteExpiry = nowUtc.Add(absoluteLifetime);
        DateTimeOffset candidateIdleExpiry = nowUtc.Add(idleLifetime);
        DateTimeOffset idleExpiry = candidateIdleExpiry <= absoluteExpiry
            ? candidateIdleExpiry
            : absoluteExpiry;

        return new AuthSession(sessionId, userId, nowUtc, idleExpiry, absoluteExpiry);
    }

    public bool IsActiveAt(DateTimeOffset nowUtc) =>
        RevokedAtUtc is null && nowUtc < IdleExpiresAtUtc && nowUtc < AbsoluteExpiresAtUtc;

    // Tiêu thụ refresh token hiện hành, gia hạn idle expiry (không vượt absolute expiry) và phát hành refresh token mới cùng family.
    public RefreshToken ConsumeAndRotate(
        RefreshToken currentToken,
        Guid newTokenId,
        string newTokenDigest,
        DateTimeOffset nowUtc,
        TimeSpan idleLifetime)
    {
        ArgumentNullException.ThrowIfNull(currentToken);

        if (!IsActiveAt(nowUtc))
        {
            throw new IdentityDomainException("Cannot rotate a refresh token for an inactive or expired session.");
        }

        if (currentToken.SessionId != Id)
        {
            throw new IdentityDomainException("Refresh token does not belong to this session family.");
        }

        if (idleLifetime <= TimeSpan.Zero)
        {
            throw new IdentityDomainException("Idle lifetime must be positive.");
        }

        if (nowUtc >= currentToken.ExpiresAtUtc)
        {
            throw new IdentityDomainException("Refresh token has expired.");
        }

        currentToken.Consume(nowUtc, newTokenId);

        DateTimeOffset candidateIdleExpiry = nowUtc.Add(idleLifetime);
        IdleExpiresAtUtc = candidateIdleExpiry <= AbsoluteExpiresAtUtc
            ? candidateIdleExpiry
            : AbsoluteExpiresAtUtc;

        if (nowUtc > LastUsedAtUtc)
        {
            LastUsedAtUtc = nowUtc;
        }

        RefreshToken nextToken = RefreshToken.Create(newTokenId, Id, newTokenDigest, nowUtc, IdleExpiresAtUtc);
        _refreshTokens.Add(nextToken);
        return nextToken;
    }

    // Đánh dấu thu hồi cả family; giữ nguyên thời điểm và lý do thu hồi đầu tiên để phục vụ truy vết.
    public bool RevokeFamily(DateTimeOffset nowUtc, string reason)
    {
        if (RevokedAtUtc is not null)
        {
            return false;
        }

        if (string.IsNullOrWhiteSpace(reason))
        {
            throw new IdentityDomainException("Revocation reason cannot be empty.");
        }

        string trimmedReason = reason.Trim();
        if (trimmedReason.Length > IdentityConstants.RevokeReasonMaxLength)
        {
            trimmedReason = trimmedReason[..IdentityConstants.RevokeReasonMaxLength];
        }

        RevokedAtUtc = nowUtc;
        RevokedReason = trimmedReason;
        return true;
    }
}
