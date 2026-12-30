namespace CourseReg.Contracts.Audit;

// Dữ liệu đầu vào bất biến cho một sự kiện audit Admin; tuyệt đối không chứa password, hash, cookie, secret, raw QR hay PII thừa.
public sealed record AdminAuditEntry
{
    public const int ActionMaxLength = 100;
    public const int TargetTypeMaxLength = 100;
    public const int TargetIdMaxLength = 128;
    public const int FailureCodeMaxLength = 64;
    public const int CorrelationIdMaxLength = 128;

    private AdminAuditEntry(
        Guid actorId,
        string action,
        string targetType,
        string targetId,
        AuditOutcome outcome,
        string correlationId,
        string? failureCode)
    {
        ActorId = actorId;
        Action = action;
        TargetType = targetType;
        TargetId = targetId;
        Outcome = outcome;
        CorrelationId = correlationId;
        FailureCode = failureCode;
    }

    public Guid ActorId { get; }

    public string Action { get; }

    public string TargetType { get; }

    public string TargetId { get; }

    public AuditOutcome Outcome { get; }

    public string CorrelationId { get; }

    public string? FailureCode { get; }

    public static AdminAuditEntry Create(
        Guid actorId,
        string action,
        string targetType,
        string targetId,
        AuditOutcome outcome,
        string correlationId,
        string? failureCode = null)
    {
        if (actorId == Guid.Empty)
        {
            throw new ArgumentException("Actor ID cannot be empty.", nameof(actorId));
        }

        string normalizedAction = NormalizeRequired(action, nameof(action), ActionMaxLength);
        string normalizedTargetType = NormalizeRequired(targetType, nameof(targetType), TargetTypeMaxLength);
        string normalizedTargetId = NormalizeRequired(targetId, nameof(targetId), TargetIdMaxLength);
        string normalizedCorrelationId = NormalizeRequired(correlationId, nameof(correlationId), CorrelationIdMaxLength);

        if (!Enum.IsDefined(outcome))
        {
            throw new ArgumentOutOfRangeException(nameof(outcome), outcome, "Unsupported audit outcome.");
        }

        string? normalizedFailureCode = string.IsNullOrWhiteSpace(failureCode)
            ? null
            : NormalizeRequired(failureCode, nameof(failureCode), FailureCodeMaxLength);

        if (outcome == AuditOutcome.Succeeded && normalizedFailureCode is not null)
        {
            throw new ArgumentException(
                "A succeeded audit entry must not specify a failure code.",
                nameof(failureCode));
        }

        return new AdminAuditEntry(
            actorId,
            normalizedAction,
            normalizedTargetType,
            normalizedTargetId,
            outcome,
            normalizedCorrelationId,
            normalizedFailureCode);
    }

    private static string NormalizeRequired(string value, string paramName, int maxLength)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(value, paramName);

        string trimmed = value.Trim();
        if (trimmed.Length > maxLength)
        {
            throw new ArgumentException(
                $"{paramName} cannot exceed {maxLength} characters.",
                paramName);
        }

        // Ký tự điều khiển có thể giả mạo dòng log hoặc bị PostgreSQL từ chối (U+0000).
        if (trimmed.Any(char.IsControl))
        {
            throw new ArgumentException(
                $"{paramName} cannot contain control characters.",
                paramName);
        }

        return trimmed;
    }
}
