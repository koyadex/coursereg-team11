namespace CourseReg.Modules.Audit.Domain;

// Ngoại lệ nghiệp vụ tầng Domain của module Audit, mang mã lỗi ổn định.
public sealed class AuditDomainException : Exception
{
    public AuditDomainException(string errorCode, string message)
        : base(message)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(errorCode);
        ErrorCode = errorCode.Trim();
    }

    public string ErrorCode { get; }
}
