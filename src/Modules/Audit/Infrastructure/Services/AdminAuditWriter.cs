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
    private readonly AuditDbContext _auditDbContext;
    private readonly IDbContextFactory<AuditDbContext> _dbContextFactory;
    private readonly IClock _clock;
    private readonly ILogger<AdminAuditWriter> _logger;

    public AdminAuditWriter(
        AuditDbContext auditDbContext,
        IDbContextFactory<AuditDbContext> dbContextFactory,
        IClock clock,
        ILogger<AdminAuditWriter> logger)
    {
        ArgumentNullException.ThrowIfNull(auditDbContext);
        ArgumentNullException.ThrowIfNull(dbContextFactory);
        ArgumentNullException.ThrowIfNull(clock);
        ArgumentNullException.ThrowIfNull(logger);

        _auditDbContext = auditDbContext;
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

        AdminAuditEvent auditEvent = AdminAuditEvent.FromEntry(entry, _clock.UtcNow);

        try
        {
            _auditDbContext.AdminAuditEvents.Add(auditEvent);
            await _auditDbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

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
    public async Task WriteFailedAdminActionAsync(
        AdminAuditEntry entry,
        CancellationToken cancellationToken = default)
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
            await using AuditDbContext isolatedContext = await _dbContextFactory
                .CreateDbContextAsync(cancellationToken)
                .ConfigureAwait(false);

            await using IDbContextTransaction transaction = await isolatedContext.Database
                .BeginTransactionAsync(cancellationToken)
                .ConfigureAwait(false);

            try
            {
                isolatedContext.AdminAuditEvents.Add(auditEvent);
                await isolatedContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
                await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
            }
            catch
            {
                await transaction.RollbackAsync(cancellationToken).ConfigureAwait(false);
                throw;
            }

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
