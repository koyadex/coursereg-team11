using System.Data.Common;
using CourseReg.Contracts.Audit;
using CourseReg.Contracts.Common;
using CourseReg.Modules.Audit.Domain;
using CourseReg.Modules.Audit.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.Logging;

namespace CourseReg.Modules.Audit.Infrastructure.Services;

// Cài đặt ghi audit Admin append-only kèm structured logging đã lọc dữ liệu nhạy cảm theo ADR-09.
public sealed partial class AdminAuditWriter : IAdminAuditWriter
{
    private static readonly TimeSpan FailedAuditWriteTimeout = TimeSpan.FromSeconds(10);

    private readonly IDbTransactionAccessor _transactionAccessor;
    private readonly IDbContextFactory<AuditDbContext> _dbContextFactory;
    private readonly IClock _clock;
    private readonly ILogger<AdminAuditWriter> _logger;

    public AdminAuditWriter(
        IDbTransactionAccessor transactionAccessor,
        IDbContextFactory<AuditDbContext> dbContextFactory,
        IClock clock,
        ILogger<AdminAuditWriter> logger)
    {
        ArgumentNullException.ThrowIfNull(transactionAccessor);
        ArgumentNullException.ThrowIfNull(dbContextFactory);
        ArgumentNullException.ThrowIfNull(clock);
        ArgumentNullException.ThrowIfNull(logger);

        _transactionAccessor = transactionAccessor;
        _dbContextFactory = dbContextFactory;
        _clock = clock;
        _logger = logger;
    }

    // Ghi audit thành công trong cùng transaction mutation hiện hành; ném lại lỗi để transaction cha rollback.
    public async Task WriteCommittedAdminActionAsync(
        AdminAuditEntry entry,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(entry);

        if (entry.Outcome != AuditOutcome.Succeeded)
        {
            throw new AuditDomainException(
                AuditErrorCodes.InvalidOutcome,
                "Committed admin audit action must have Succeeded outcome.");
        }

        // Transaction đã kết thúc hoặc đã dispose cũng bị từ chối: Connection là null hoặc provider ném lỗi khi dùng lại.
        DbTransaction? transaction = _transactionAccessor.Current;
        if (transaction?.Connection is not { } connection)
        {
            throw new AuditDomainException(
                AuditErrorCodes.TransactionRequired,
                "Committed admin audit action must be written inside the active mutation transaction.");
        }

        AdminAuditEvent auditEvent = AdminAuditEvent.FromEntry(entry, _clock.UtcNow);

        try
        {
            // Context mới cho mỗi lần ghi để event lỗi không còn bị track và ghi lại ở lần sau.
            await using AuditDbContext auditDbContext = await _dbContextFactory
                .CreateDbContextAsync(cancellationToken)
                .ConfigureAwait(false);

            // Dùng chung connection của mutation; quyền commit/rollback/dispose vẫn thuộc transaction cha.
            auditDbContext.Database.SetDbConnection(connection);
            await auditDbContext.Database
                .UseTransactionAsync(transaction, cancellationToken)
                .ConfigureAwait(false);

            auditDbContext.AdminAuditEvents.Add(auditEvent);
            await auditDbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

            LogAdminAuditRecorded(
                _logger,
                auditEvent.Id,
                auditEvent.ActorId,
                auditEvent.Action,
                auditEvent.TargetType,
                auditEvent.TargetId,
                auditEvent.Outcome,
                auditEvent.FailureCode,
                auditEvent.CorrelationId);
        }
        catch (Exception ex)
        {
            LogAdminAuditWriteFailed(
                _logger,
                ex,
                entry.Action,
                entry.TargetType,
                entry.TargetId,
                entry.Outcome,
                entry.CorrelationId);
            throw;
        }
    }

    // Ghi audit thất bại trên một DbContext và transaction riêng độc lập để không mất log khi mutation chính rollback.
    public async Task WriteFailedAdminActionAsync(AdminAuditEntry entry)
    {
        ArgumentNullException.ThrowIfNull(entry);

        if (entry.Outcome != AuditOutcome.Failed)
        {
            throw new AuditDomainException(
                AuditErrorCodes.InvalidOutcome,
                "Failed admin audit action must have Failed outcome.");
        }

        AdminAuditEvent auditEvent = AdminAuditEvent.FromEntry(entry, _clock.UtcNow);

        try
        {
            using CancellationTokenSource timeout = new(FailedAuditWriteTimeout);

            await using AuditDbContext isolatedContext = await _dbContextFactory
                .CreateDbContextAsync(timeout.Token)
                .ConfigureAwait(false);

            // Dispose tự rollback nếu chưa commit, nên lỗi gốc không bị lỗi rollback che mất.
            await using IDbContextTransaction transaction = await isolatedContext.Database
                .BeginTransactionAsync(timeout.Token)
                .ConfigureAwait(false);

            isolatedContext.AdminAuditEvents.Add(auditEvent);
            await isolatedContext.SaveChangesAsync(timeout.Token).ConfigureAwait(false);
            await transaction.CommitAsync(timeout.Token).ConfigureAwait(false);

            LogAdminAuditRecorded(
                _logger,
                auditEvent.Id,
                auditEvent.ActorId,
                auditEvent.Action,
                auditEvent.TargetType,
                auditEvent.TargetId,
                auditEvent.Outcome,
                auditEvent.FailureCode,
                auditEvent.CorrelationId);
        }
        catch (Exception ex)
        {
            LogAdminAuditWriteFailed(
                _logger,
                ex,
                entry.Action,
                entry.TargetType,
                entry.TargetId,
                entry.Outcome,
                entry.CorrelationId);
            throw;
        }
    }

    // Chỉ log tập trường an toàn cố định; không log password, hash, cookie, secret, raw QR token hay PII.
    [LoggerMessage(
        EventId = 1701,
        Level = LogLevel.Information,
        Message = "Admin audit recorded. AuditEventId={AuditEventId} ActorId={ActorId} Action={Action} TargetType={TargetType} TargetId={TargetId} Outcome={Outcome} FailureCode={FailureCode} CorrelationId={CorrelationId}")]
    private static partial void LogAdminAuditRecorded(
        ILogger logger,
        Guid auditEventId,
        Guid actorId,
        string action,
        string targetType,
        string targetId,
        AuditOutcome outcome,
        string? failureCode,
        string correlationId);

    [LoggerMessage(
        EventId = 1702,
        Level = LogLevel.Error,
        Message = "Admin audit write failed. Code=" + AuditErrorCodes.AuditWriteFailed + " Action={Action} TargetType={TargetType} TargetId={TargetId} Outcome={Outcome} CorrelationId={CorrelationId}")]
    private static partial void LogAdminAuditWriteFailed(
        ILogger logger,
        Exception exception,
        string action,
        string targetType,
        string targetId,
        AuditOutcome outcome,
        string correlationId);
}
