using System.Data.Common;
using CourseReg.Contracts.Audit;
using CourseReg.Contracts.Common;
using CourseReg.Contracts.Identity;
using CourseReg.Modules.Identity.Domain;
using CourseReg.Modules.Identity.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using ModuleIdentityConstants = CourseReg.Contracts.Identity.IdentityConstants;

namespace CourseReg.Modules.Identity.Infrastructure.Services;

// Triển khai tra cứu và khóa/mở khóa tài khoản Sinh viên cho Admin kèm kiểm tra phạm vi Khoa, thu hồi phiên và ghi audit theo ADR-09.
internal sealed partial class AdminStudentAccountService : IAdminStudentAccountService
{
    private const string AccountLockedRevokeReason = "account_locked";
    private const int MaxPageSize = 100;

    private readonly IdentityDbContext _dbContext;
    private readonly IDbContextFactory<IdentityDbContext> _dbContextFactory;
    private readonly ITransactionScope _transactionScope;
    private readonly IDbTransactionAccessor _transactionAccessor;
    private readonly IAdminAuditWriter _adminAuditWriter;
    private readonly IClock _clock;
    private readonly ILogger<AdminStudentAccountService> _logger;

    public AdminStudentAccountService(
        IdentityDbContext dbContext,
        IDbContextFactory<IdentityDbContext> dbContextFactory,
        ITransactionScope transactionScope,
        IDbTransactionAccessor transactionAccessor,
        IAdminAuditWriter adminAuditWriter,
        IClock clock,
        ILogger<AdminStudentAccountService> logger)
    {
        ArgumentNullException.ThrowIfNull(dbContext);
        ArgumentNullException.ThrowIfNull(dbContextFactory);
        ArgumentNullException.ThrowIfNull(transactionScope);
        ArgumentNullException.ThrowIfNull(transactionAccessor);
        ArgumentNullException.ThrowIfNull(adminAuditWriter);
        ArgumentNullException.ThrowIfNull(clock);
        ArgumentNullException.ThrowIfNull(logger);

        _dbContext = dbContext;
        _dbContextFactory = dbContextFactory;
        _transactionScope = transactionScope;
        _transactionAccessor = transactionAccessor;
        _adminAuditWriter = adminAuditWriter;
        _clock = clock;
        _logger = logger;
    }

    public async Task<OperationResult<PagedStudentResult>> SearchStudentsAsync(
        ActorContext actor,
        string? query,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(actor);

        if (!HasAdminScope(actor))
        {
            return OperationResult.Failure<PagedStudentResult>(
                CommonErrorCodes.Forbidden,
                IdentityMessageKeys.Forbidden,
                actor.CorrelationId);
        }

        if (page < 1 || pageSize is < 1 or > MaxPageSize)
        {
            return OperationResult.Failure<PagedStudentResult>(
                IdentityErrorCodes.InvalidInput,
                IdentityMessageKeys.InvalidInput,
                actor.CorrelationId);
        }

        // Ký tự điều khiển không thể có trong MSSV và U+0000 bị PostgreSQL từ chối.
        string? searchTerm = string.IsNullOrWhiteSpace(query) ? null : query.Trim();
        if (searchTerm is not null
            && (searchTerm.Length > ModuleIdentityConstants.LoginIdMaxLength || searchTerm.Any(char.IsControl)))
        {
            return OperationResult.Failure<PagedStudentResult>(
                IdentityErrorCodes.InvalidInput,
                IdentityMessageKeys.InvalidInput,
                actor.CorrelationId);
        }

        var baseQuery =
            from student in _dbContext.StudentAccounts.AsNoTracking()
            join user in _dbContext.UserAccounts.AsNoTracking()
                on student.Id equals user.Id
            where user.Role == ActorRole.Student
            select new { student, user };

        // Áp dụng bộ lọc phạm vi Khoa phía server cho Admin Khoa; Admin cấp cao xem toàn trường.
        if (actor.Role == ActorRole.FacultyAdmin)
        {
            Guid facultyId = actor.FacultyId!.Value;
            baseQuery = baseQuery.Where(x => x.student.FacultyId == facultyId);
        }

        if (searchTerm is not null)
        {
            string pattern = $"%{EscapeLikePattern(searchTerm)}%";
            baseQuery = baseQuery.Where(x => EF.Functions.ILike(x.student.StudentCode, pattern, "\\"));
        }

        int totalCount = await baseQuery.CountAsync(cancellationToken).ConfigureAwait(false);
        long skip = (long)(page - 1) * pageSize;

        List<StudentAccountListItem> items = skip >= totalCount
            ? []
            : await baseQuery
                .OrderBy(x => x.student.StudentCode)
                .ThenBy(x => x.student.Id)
                .Skip((int)skip)
                .Take(pageSize)
                .Select(x => new StudentAccountListItem(
                    x.student.Id,
                    x.student.StudentCode,
                    x.user.FullName,
                    x.user.IsLocked))
                .ToListAsync(cancellationToken)
                .ConfigureAwait(false);

        return OperationResult.Success(new PagedStudentResult(items, totalCount, page, pageSize));
    }

    public async Task<OperationResult<StudentAccountListItem>> GetStudentSummaryAsync(
        ActorContext actor,
        Guid studentId,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(actor);

        if (!HasAdminScope(actor))
        {
            return OperationResult.Failure<StudentAccountListItem>(
                CommonErrorCodes.Forbidden,
                IdentityMessageKeys.Forbidden,
                actor.CorrelationId);
        }

        if (studentId == Guid.Empty)
        {
            return OperationResult.Failure<StudentAccountListItem>(
                IdentityErrorCodes.InvalidInput,
                IdentityMessageKeys.InvalidInput,
                actor.CorrelationId);
        }

        var row = await (
                from student in _dbContext.StudentAccounts.AsNoTracking()
                join user in _dbContext.UserAccounts.AsNoTracking()
                    on student.Id equals user.Id
                where student.Id == studentId && user.Role == ActorRole.Student
                select new
                {
                    student.Id,
                    student.StudentCode,
                    student.FacultyId,
                    user.FullName,
                    user.IsLocked
                })
            .SingleOrDefaultAsync(cancellationToken)
            .ConfigureAwait(false);

        if (row is null)
        {
            return OperationResult.Failure<StudentAccountListItem>(
                IdentityErrorCodes.AccountNotFound,
                IdentityMessageKeys.AccountNotFound,
                actor.CorrelationId);
        }

        if (actor.Role == ActorRole.FacultyAdmin && row.FacultyId != actor.FacultyId!.Value)
        {
            return OperationResult.Failure<StudentAccountListItem>(
                CommonErrorCodes.Forbidden,
                IdentityMessageKeys.Forbidden,
                actor.CorrelationId);
        }

        return OperationResult.Success(new StudentAccountListItem(
            row.Id,
            row.StudentCode,
            row.FullName,
            row.IsLocked));
    }

    public async Task<OperationResult<StudentAccountListItem>> SetStudentLockAsync(
        ActorContext actor,
        Guid studentId,
        bool locked,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(actor);

        string action = locked ? IdentityAuditActions.LockStudent : IdentityAuditActions.UnlockStudent;

        if (!HasAdminScope(actor))
        {
            await TryWriteFailedAuditAsync(actor, action, studentId, CommonErrorCodes.Forbidden)
                .ConfigureAwait(false);

            return OperationResult.Failure<StudentAccountListItem>(
                CommonErrorCodes.Forbidden,
                IdentityMessageKeys.Forbidden,
                actor.CorrelationId);
        }

        if (studentId == Guid.Empty)
        {
            return OperationResult.Failure<StudentAccountListItem>(
                IdentityErrorCodes.InvalidInput,
                IdentityMessageKeys.InvalidInput,
                actor.CorrelationId);
        }

        SetStudentLockOutcome outcome;
        try
        {
            outcome = await _transactionScope
                .ExecuteAsync(
                    ct => ExecuteSetStudentLockInTransactionAsync(actor, studentId, locked, action, ct),
                    cancellationToken)
                .ConfigureAwait(false);
        }
        catch (TransactionOutcomeUnknownException ex)
        {
            // Dữ liệu và audit Succeeded có thể đã được lưu; ghi thêm audit Failed sẽ làm nhật ký mâu thuẫn.
            LogLockOutcomeUnknown(_logger, ex, actor.UserId, studentId, action, actor.CorrelationId);
            throw;
        }
        catch (Exception)
        {
            // Transaction chính đã rollback; ghi audit thất bại độc lập nhưng không nuốt exception gốc.
            await TryWriteFailedAuditAsync(actor, action, studentId, CommonErrorCodes.UnexpectedError)
                .ConfigureAwait(false);
            throw;
        }

        if (outcome.FailureCode is not null)
        {
            await TryWriteFailedAuditAsync(actor, action, studentId, outcome.FailureCode)
                .ConfigureAwait(false);

            return OperationResult.Failure<StudentAccountListItem>(
                outcome.FailureCode,
                outcome.FailureMessageKey!,
                actor.CorrelationId);
        }

        if (outcome.Changed)
        {
            LogStudentAccountLockChanged(
                _logger,
                actor.UserId,
                studentId,
                action,
                outcome.RevokedSessionCount,
                actor.CorrelationId);
        }

        return OperationResult.Success(outcome.Item!);
    }

    private async Task<SetStudentLockOutcome> ExecuteSetStudentLockInTransactionAsync(
        ActorContext actor,
        Guid studentId,
        bool locked,
        string action,
        CancellationToken cancellationToken)
    {
        DbTransaction? transaction = _transactionAccessor.Current;
        if (transaction?.Connection is not { } connection)
        {
            throw new InvalidOperationException(
                "An active database transaction is required to lock or unlock a student account.");
        }

        // Tạo DbContext mới gắn vào transaction đang mở để tránh làm bẩn scoped context.
        await using IdentityDbContext txDb = await _dbContextFactory
            .CreateDbContextAsync(cancellationToken)
            .ConfigureAwait(false);

        // Dùng chung connection của transaction cha; EF Core không dispose connection truyền từ bên ngoài.
        txDb.Database.SetDbConnection(connection);
        await txDb.Database
            .UseTransactionAsync(transaction, cancellationToken)
            .ConfigureAwait(false);

        // Khóa user_account trước để giữ đúng thứ tự khóa (user_account -> auth_session -> refresh_token) và tránh deadlock.
        List<Guid> lockedUserIds = await txDb.Database
            .SqlQuery<Guid>($"SELECT user_id AS \"Value\" FROM user_account WHERE user_id = {studentId} FOR UPDATE")
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        if (lockedUserIds.Count == 0)
        {
            return SetStudentLockOutcome.Fail(
                IdentityErrorCodes.AccountNotFound,
                IdentityMessageKeys.AccountNotFound);
        }

        StudentAccount? student = await txDb.StudentAccounts
            .Include(x => x.UserAccount)
            .SingleOrDefaultAsync(x => x.Id == studentId, cancellationToken)
            .ConfigureAwait(false);

        if (student is null || student.UserAccount.Role != ActorRole.Student)
        {
            return SetStudentLockOutcome.Fail(
                IdentityErrorCodes.AccountNotFound,
                IdentityMessageKeys.AccountNotFound);
        }

        if (actor.Role == ActorRole.FacultyAdmin && student.FacultyId != actor.FacultyId!.Value)
        {
            return SetStudentLockOutcome.Fail(
                CommonErrorCodes.Forbidden,
                IdentityMessageKeys.Forbidden);
        }

        DateTimeOffset nowUtc = _clock.UtcNow;

        if (student.IsLocked == locked)
        {
            if (locked)
            {
                // Đảm bảo không còn phiên hoạt động tồn dư khi tài khoản đã ở trạng thái khóa;
                // không sửa user_account.UpdatedAtUtc và không ghi thêm audit Succeeded trùng lặp.
                int lingeringRevoked = await RevokeActiveSessionsAsync(txDb, studentId, nowUtc, cancellationToken)
                    .ConfigureAwait(false);
                if (lingeringRevoked > 0)
                {
                    await txDb.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
                    LogLingeringSessionsRevoked(_logger, studentId, lingeringRevoked, actor.CorrelationId);
                }
            }

            return SetStudentLockOutcome.Ok(ToListItem(student), revokedSessionCount: 0, changed: false);
        }

        int revokedCount = 0;
        if (locked)
        {
            student.Lock(nowUtc);
            revokedCount = await RevokeActiveSessionsAsync(txDb, studentId, nowUtc, cancellationToken)
                .ConfigureAwait(false);
        }
        else
        {
            student.Unlock(nowUtc);
        }

        await txDb.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

        // Ghi audit thành công cùng transaction; nếu audit lỗi sẽ ném exception để rollback cả lock và revoke session.
        AdminAuditEntry auditEntry = AdminAuditEntry.Create(
            actor.UserId,
            action,
            IdentityAuditActions.TargetTypeStudentAccount,
            studentId.ToString("D"),
            AuditOutcome.Succeeded,
            actor.CorrelationId);

        await _adminAuditWriter
            .WriteCommittedAdminActionAsync(auditEntry, cancellationToken)
            .ConfigureAwait(false);

        return SetStudentLockOutcome.Ok(ToListItem(student), revokedCount, changed: true);
    }

    private static async Task<int> RevokeActiveSessionsAsync(
        IdentityDbContext txDb,
        Guid studentId,
        DateTimeOffset nowUtc,
        CancellationToken cancellationToken)
    {
        // Khóa các phiên chưa thu hồi theo thứ tự session_id để đồng nhất với IdentityAuthService.
        _ = await txDb.Database
            .SqlQuery<Guid>($"SELECT session_id AS \"Value\" FROM auth_session WHERE user_id = {studentId} AND revoked_at_utc IS NULL ORDER BY session_id FOR UPDATE")
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        List<AuthSession> activeSessions = await txDb.AuthSessions
            .Where(x => x.UserId == studentId && x.RevokedAtUtc == null)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        int revokedCount = 0;
        foreach (AuthSession session in activeSessions)
        {
            if (session.RevokeFamily(nowUtc, AccountLockedRevokeReason))
            {
                revokedCount++;
            }
        }

        return revokedCount;
    }

    private async Task TryWriteFailedAuditAsync(
        ActorContext actor,
        string action,
        Guid targetStudentId,
        string failureCode)
    {
        string targetId = targetStudentId.ToString("D");

        try
        {
            AdminAuditEntry entry = AdminAuditEntry.Create(
                actor.UserId,
                action,
                IdentityAuditActions.TargetTypeStudentAccount,
                targetId,
                AuditOutcome.Failed,
                actor.CorrelationId,
                failureCode);

            await _adminAuditWriter
                .WriteFailedAdminActionAsync(entry)
                .ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            // Không để lỗi ghi audit thất bại che mất kết quả từ chối nghiệp vụ hoặc exception gốc.
            LogFailedAdminAuditWriteError(
                _logger,
                ex,
                actor.UserId,
                action,
                targetId,
                failureCode,
                actor.CorrelationId);
        }
    }

    private static bool HasAdminScope(ActorContext actor) =>
        actor.Role switch
        {
            ActorRole.SystemAdmin => true,
            ActorRole.FacultyAdmin => actor.FacultyId is { } facultyId && facultyId != Guid.Empty,
            _ => false
        };

    private static string EscapeLikePattern(string value) =>
        value
            .Replace("\\", "\\\\", StringComparison.Ordinal)
            .Replace("%", "\\%", StringComparison.Ordinal)
            .Replace("_", "\\_", StringComparison.Ordinal);

    private static StudentAccountListItem ToListItem(StudentAccount student) =>
        new(student.Id, student.StudentCode, student.UserAccount.FullName, student.IsLocked);

    private sealed record SetStudentLockOutcome(
        StudentAccountListItem? Item,
        int RevokedSessionCount,
        bool Changed,
        string? FailureCode,
        string? FailureMessageKey)
    {
        public static SetStudentLockOutcome Ok(
            StudentAccountListItem item,
            int revokedSessionCount,
            bool changed) =>
            new(item, revokedSessionCount, changed, null, null);

        public static SetStudentLockOutcome Fail(string errorCode, string messageKey) =>
            new(null, 0, false, errorCode, messageKey);
    }

    // Chỉ log các trường định danh kỹ thuật an toàn; không log họ tên, MSSV, password hash hay payload.
    [LoggerMessage(
        EventId = 2201,
        Level = LogLevel.Information,
        Message = "Student account lock state updated. ActorId={ActorId} StudentId={StudentId} Action={Action} RevokedSessionCount={RevokedSessionCount} CorrelationId={CorrelationId}")]
    private static partial void LogStudentAccountLockChanged(
        ILogger logger,
        Guid actorId,
        Guid studentId,
        string action,
        int revokedSessionCount,
        string correlationId);

    [LoggerMessage(
        EventId = 2202,
        Level = LogLevel.Warning,
        Message = "Revoked lingering active session(s) on already-locked student account. StudentId={StudentId} RevokedSessionCount={RevokedSessionCount} CorrelationId={CorrelationId}")]
    private static partial void LogLingeringSessionsRevoked(
        ILogger logger,
        Guid studentId,
        int revokedSessionCount,
        string correlationId);

    [LoggerMessage(
        EventId = 2203,
        Level = LogLevel.Error,
        Message = "Failed to record failed admin audit event. ActorId={ActorId} Action={Action} TargetId={TargetId} FailureCode={FailureCode} CorrelationId={CorrelationId}")]
    private static partial void LogFailedAdminAuditWriteError(
        ILogger logger,
        Exception exception,
        Guid actorId,
        string action,
        string targetId,
        string failureCode,
        string correlationId);

    [LoggerMessage(
        EventId = 2204,
        Level = LogLevel.Error,
        Message = "Student account lock commit was not acknowledged; the change may have been applied. ActorId={ActorId} StudentId={StudentId} Action={Action} CorrelationId={CorrelationId}")]
    private static partial void LogLockOutcomeUnknown(
        ILogger logger,
        Exception exception,
        Guid actorId,
        Guid studentId,
        string action,
        string correlationId);
}
