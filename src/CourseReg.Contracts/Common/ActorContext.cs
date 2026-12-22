namespace CourseReg.Contracts.Common;

// Vai trò người thao tác được xác định theo baseline DOC-BA-001 v1.9.
public enum ActorRole
{
    Student = 1,
    FacultyAdmin = 2,
    SystemAdmin = 3
}

// Ngữ cảnh người thao tác hiện hành do máy chủ xác minh; không chứa PII hay tin cậy claim vai trò từ client.
public sealed record ActorContext(
    Guid UserId,
    Guid SessionId,
    ActorRole Role,
    Guid? FacultyId,
    string CorrelationId);
