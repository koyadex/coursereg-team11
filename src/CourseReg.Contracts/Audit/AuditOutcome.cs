namespace CourseReg.Contracts.Audit;

// Kết quả của một thao tác quản trị được ghi nhận vào nhật ký audit theo ADR-09.
public enum AuditOutcome
{
    Succeeded = 1,
    Failed = 2
}
