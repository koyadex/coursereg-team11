namespace CourseReg.Contracts.Audit;

// Mã lỗi ổn định của module Audit dùng cho ánh xạ ProblemDetails và structured logging.
public static class AuditErrorCodes
{
    public const string InvalidEntry = "Audit.InvalidEntry";
    public const string InvalidOutcome = "Audit.InvalidOutcome";
    public const string InvalidRetentionCutoff = "Audit.InvalidRetentionCutoff";
    public const string TransactionRequired = "Audit.TransactionRequired";
    public const string AuditWriteFailed = "Audit.WriteFailed";
    public const string RetentionCommandFailed = "Audit.RetentionCommandFailed";
}
