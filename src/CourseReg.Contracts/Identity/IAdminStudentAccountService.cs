using CourseReg.Contracts.Common;

namespace CourseReg.Contracts.Identity;

// Cổng nghiệp vụ tra cứu và khóa/mở khóa tài khoản Sinh viên dành cho Admin theo phạm vi quyền hiện hành.
public interface IAdminStudentAccountService
{
    Task<OperationResult<PagedStudentResult>> SearchStudentsAsync(
        ActorContext actor,
        string? query,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default);

    Task<OperationResult<StudentAccountListItem>> GetStudentSummaryAsync(
        ActorContext actor,
        Guid studentId,
        CancellationToken cancellationToken = default);

    Task<OperationResult<StudentAccountListItem>> SetStudentLockAsync(
        ActorContext actor,
        Guid studentId,
        bool locked,
        CancellationToken cancellationToken = default);
}
