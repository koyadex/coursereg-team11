using CourseReg.Contracts.Common;
using CourseReg.Contracts.Identity;
using CourseReg.Modules.Identity.Domain;
using CourseReg.Modules.Identity.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace CourseReg.Modules.Identity.Infrastructure.Services;

// Đọc trực tiếp trạng thái session, trạng thái khóa, vai trò và phạm vi Khoa hiện hành từ PostgreSQL trên mỗi request.
internal sealed class IdentityActorResolver : IActorResolver
{
    private readonly IdentityDbContext _dbContext;
    private readonly IClock _clock;

    public IdentityActorResolver(IdentityDbContext dbContext, IClock clock)
    {
        _dbContext = dbContext;
        _clock = clock;
    }

    public async Task<OperationResult<ActorContext>> GetCurrentActorAsync(
        Guid userId,
        Guid sessionId,
        string correlationId,
        CancellationToken cancellationToken = default)
    {
        if (userId == Guid.Empty || sessionId == Guid.Empty || string.IsNullOrWhiteSpace(correlationId))
        {
            return OperationResult.Failure<ActorContext>(
                IdentityErrorCodes.SessionInvalid,
                IdentityMessageKeys.SessionInvalid,
                correlationId);
        }

        DateTimeOffset nowUtc = _clock.UtcNow;

        AuthSession? session = await _dbContext.AuthSessions
            .AsNoTracking()
            .SingleOrDefaultAsync(x => x.Id == sessionId && x.UserId == userId, cancellationToken);

        if (session is null || !session.IsActiveAt(nowUtc))
        {
            return OperationResult.Failure<ActorContext>(
                IdentityErrorCodes.SessionInvalid,
                IdentityMessageKeys.SessionInvalid,
                correlationId);
        }

        UserAccount? user = await _dbContext.UserAccounts
            .AsNoTracking()
            .SingleOrDefaultAsync(x => x.Id == userId, cancellationToken);

        if (user is null)
        {
            return OperationResult.Failure<ActorContext>(
                IdentityErrorCodes.SessionInvalid,
                IdentityMessageKeys.SessionInvalid,
                correlationId);
        }

        if (user.IsLocked)
        {
            return OperationResult.Failure<ActorContext>(
                IdentityErrorCodes.AccountLocked,
                IdentityMessageKeys.AccountLocked,
                correlationId);
        }

        if (user.Role == ActorRole.Student)
        {
            Guid? facultyId = await _dbContext.StudentAccounts
                .AsNoTracking()
                .Where(x => x.Id == userId)
                .Select(x => (Guid?)x.FacultyId)
                .SingleOrDefaultAsync(cancellationToken);

            if (facultyId is null || facultyId == Guid.Empty)
            {
                return OperationResult.Failure<ActorContext>(
                    IdentityErrorCodes.SessionInvalid,
                    IdentityMessageKeys.SessionInvalid,
                    correlationId);
            }

            return OperationResult.Success(
                ActorContext.Create(user.Id, session.Id, ActorRole.Student, facultyId, correlationId));
        }

        AdminAccount? admin = await _dbContext.AdminAccounts
            .AsNoTracking()
            .SingleOrDefaultAsync(x => x.Id == userId, cancellationToken);

        if (admin is null)
        {
            return OperationResult.Failure<ActorContext>(
                IdentityErrorCodes.SessionInvalid,
                IdentityMessageKeys.SessionInvalid,
                correlationId);
        }

        // Vai trò và phạm vi Khoa luôn lấy từ bảng admin_account hiện hành, không bao giờ tin JWT claim.
        return OperationResult.Success(
            ActorContext.Create(user.Id, session.Id, admin.Role, admin.FacultyId, correlationId));
    }
}
