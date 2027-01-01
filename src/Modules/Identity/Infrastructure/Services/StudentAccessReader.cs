using CourseReg.Contracts.Identity;
using CourseReg.Modules.Identity.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace CourseReg.Modules.Identity.Infrastructure.Services;

// Cung cấp trạng thái truy cập và phạm vi của Sinh viên cho các module nghiệp vụ khác mà không lộ EF entity.
internal sealed class StudentAccessReader : IStudentAccessReader
{
    private readonly IdentityDbContext _dbContext;

    public StudentAccessReader(IdentityDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<StudentAccessInfo> GetStudentAccessAsync(
        Guid studentId,
        CancellationToken cancellationToken = default)
    {
        if (studentId == Guid.Empty)
        {
            return new StudentAccessInfo(studentId, StudentAccessStatus.NotFound, null, null, null);
        }

        var row = await (
                from student in _dbContext.StudentAccounts.AsNoTracking()
                join user in _dbContext.UserAccounts.AsNoTracking()
                    on student.Id equals user.Id
                where student.Id == studentId
                select new
                {
                    student.Id,
                    user.IsLocked,
                    student.FacultyId,
                    student.MajorId,
                    student.CohortId
                })
            .SingleOrDefaultAsync(cancellationToken);

        if (row is null)
        {
            return new StudentAccessInfo(studentId, StudentAccessStatus.NotFound, null, null, null);
        }

        StudentAccessStatus status = row.IsLocked
            ? StudentAccessStatus.Locked
            : StudentAccessStatus.Active;

        return new StudentAccessInfo(row.Id, status, row.FacultyId, row.MajorId, row.CohortId);
    }
}
