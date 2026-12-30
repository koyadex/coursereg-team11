using CourseReg.Contracts.Audit;

namespace CourseReg.Modules.Audit.Domain;

// Thực thể audit Admin bất biến (append-only): khóa constructor và toàn bộ setter, chỉ khởi tạo qua factory method Create.
public sealed class AdminAuditEvent
{
    private AdminAuditEvent()
    {
        Action = string.Empty;
        TargetType = string.Empty;
        TargetId = string.Empty;
        CorrelationId = string.Empty;
    }

    private AdminAuditEvent(
        Guid id,
        Guid actorId,
        string action,
        string targetType,
        string targetId,
        AuditOutcome outcome,
        string? failureCode,
        string correlationId,
        DateTimeOffset createdAtUtc)
    {
        Id = id;
        ActorId = actorId;
        Action = action;
        TargetType = targetType;
        TargetId = targetId;
        Outcome = outcome;
        FailureCode = failureCode;
        CorrelationId = correlationId;
        CreatedAtUtc = createdAtUtc;
    }

    public Guid Id { get; private set; }

    public Guid ActorId { get; private set; }

    public string Action { get; private set; }

    public string TargetType { get; private set; }

    public string TargetId { get; private set; }

    public AuditOutcome Outcome { get; private set; }

    public string? FailureCode { get; private set; }

    public string CorrelationId { get; private set; }

    public DateTimeOffset CreatedAtUtc { get; private set; }

    public static AdminAuditEvent Create(
        Guid actorId,
        string action,
        string targetType,
        string targetId,
        AuditOutcome outcome,
        string correlationId,
        DateTimeOffset createdAtUtc,
        string? failureCode = null,
        Guid? id = null)
    {
        Guid eventId = EnsureEventId(id);

        if (actorId == Guid.Empty)
        {
            throw new AuditDomainException(
                AuditErrorCodes.InvalidEntry,
                "Actor ID cannot be empty.");
        }

        string normalizedAction = EnsureRequiredText(action, nameof(action), AdminAuditEntry.ActionMaxLength);
        string normalizedTargetType = EnsureRequiredText(targetType, nameof(targetType), AdminAuditEntry.TargetTypeMaxLength);
        string normalizedTargetId = EnsureRequiredText(targetId, nameof(targetId), AdminAuditEntry.TargetIdMaxLength);
        string normalizedCorrelationId = EnsureRequiredText(correlationId, nameof(correlationId), AdminAuditEntry.CorrelationIdMaxLength);

        if (!Enum.IsDefined(outcome))
        {
            throw new AuditDomainException(
                AuditErrorCodes.InvalidOutcome,
                "Audit outcome must be Succeeded or Failed.");
        }

        string? normalizedFailureCode = string.IsNullOrWhiteSpace(failureCode)
            ? null
            : EnsureRequiredText(failureCode, nameof(failureCode), AdminAuditEntry.FailureCodeMaxLength);

        if (outcome == AuditOutcome.Succeeded && normalizedFailureCode is not null)
        {
            throw new AuditDomainException(
                AuditErrorCodes.InvalidEntry,
                "Succeeded audit event must not contain a failure code.");
        }

        if (createdAtUtc == DateTimeOffset.MinValue)
        {
            throw new AuditDomainException(
                AuditErrorCodes.InvalidEntry,
                "Audit timestamp must be a valid UTC instant.");
        }

        return new AdminAuditEvent(
            eventId,
            actorId,
            normalizedAction,
            normalizedTargetType,
            normalizedTargetId,
            outcome,
            normalizedFailureCode,
            normalizedCorrelationId,
            createdAtUtc.ToUniversalTime());
    }

    public static AdminAuditEvent FromEntry(
        AdminAuditEntry entry,
        DateTimeOffset createdAtUtc,
        Guid? id = null)
    {
        ArgumentNullException.ThrowIfNull(entry);

        return Create(
            entry.ActorId,
            entry.Action,
            entry.TargetType,
            entry.TargetId,
            entry.Outcome,
            entry.CorrelationId,
            createdAtUtc,
            entry.FailureCode,
            id);
    }

    private static Guid EnsureEventId(Guid? id)
    {
        if (id is null)
        {
            return Guid.NewGuid();
        }

        if (id.Value == Guid.Empty)
        {
            throw new AuditDomainException(
                AuditErrorCodes.InvalidEntry,
                "Audit event ID cannot be empty.");
        }

        return id.Value;
    }

    private static string EnsureRequiredText(string value, string paramName, int maxLength)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new AuditDomainException(
                AuditErrorCodes.InvalidEntry,
                $"{paramName} cannot be empty or whitespace.");
        }

        string trimmed = value.Trim();
        if (trimmed.Length > maxLength)
        {
            throw new AuditDomainException(
                AuditErrorCodes.InvalidEntry,
                $"{paramName} cannot exceed {maxLength} characters.");
        }

        if (trimmed.Any(char.IsControl))
        {
            throw new AuditDomainException(
                AuditErrorCodes.InvalidEntry,
                $"{paramName} cannot contain control characters.");
        }

        return trimmed;
    }
}
