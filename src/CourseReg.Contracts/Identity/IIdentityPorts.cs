using CourseReg.Contracts.Common;

namespace CourseReg.Contracts.Identity;

// Cổng đọc trạng thái session/account và role/scope hiện hành từ DB trên mỗi request được bảo vệ.
public interface IActorResolver
{
    Task<OperationResult<ActorContext>> GetCurrentActorAsync(
        Guid userId,
        Guid sessionId,
        string correlationId,
        CancellationToken cancellationToken = default);
}

// Cổng kiểm tra chữ ký, issuer, audience, kid và thời hạn của access JWT (không quyết định role/scope).
public interface IAccessTokenValidator
{
    OperationResult<ValidatedAccessToken> ValidateAccessToken(string token, string correlationId);
}

// Cổng đọc trạng thái khóa và thông tin phạm vi của Sinh viên cho các module nghiệp vụ khác.
public interface IStudentAccessReader
{
    Task<StudentAccessInfo> GetStudentAccessAsync(
        Guid studentId,
        CancellationToken cancellationToken = default);
}
