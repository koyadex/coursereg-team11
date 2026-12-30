using CourseReg.Contracts.Audit;
using CourseReg.Contracts.Common;
using CourseReg.Modules.Audit.Domain;
using CourseReg.Modules.Audit.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace CourseReg.Modules.Audit.Infrastructure.Services;

// Lệnh bảo trì xóa bản ghi audit Admin quá hạn bằng ExecuteDeleteAsync; chỉ tác động duy nhất bảng admin_audit_event.
public sealed partial class AuditRetentionCommand : IAuditRetentionCommand
{
    private readonly IDbContextFactory<AuditDbContext> _dbContextFactory;
    private readonly IClock _clock;
    private readonly ILogger<AuditRetentionCommand> _logger;

    public AuditRetentionCommand(
        IDbContextFactory<AuditDbContext> dbContextFactory,
        IClock clock,
        ILogger<AuditRetentionCommand> logger)
    {
        ArgumentNullException.ThrowIfNull(dbContextFactory);
        ArgumentNullException.ThrowIfNull(clock);
        ArgumentNullException.ThrowIfNull(logger);

        _dbContextFactory = dbContextFactory;
        _clock = clock;
        _logger = logger;
    }

    public async Task<int> PurgeExpiredAsync(
        DateTimeOffset beforeUtc,
        CancellationToken cancellationToken = default)
    {
        if (beforeUtc == DateTimeOffset.MinValue)
        {
            throw new AuditDomainException(
                AuditErrorCodes.InvalidRetentionCutoff,
                "Retention cutoff timestamp must be a valid UTC instant.");
        }

        DateTimeOffset cutoffUtc = beforeUtc.ToUniversalTime();
        DateTimeOffset latestAllowedCutoffUtc = _clock.UtcNow.AddDays(-AuditRetentionConstants.DefaultRetentionDays);

        if (cutoffUtc > latestAllowedCutoffUtc)
        {
            throw new AuditDomainException(
                AuditErrorCodes.InvalidRetentionCutoff,
                $"Retention cutoff must be at least {AuditRetentionConstants.DefaultRetentionDays} days in the past.");
        }

        try
        {
            await using AuditDbContext dbContext = await _dbContextFactory
                .CreateDbContextAsync(cancellationToken)
                .ConfigureAwait(false);

            int deletedCount = await dbContext.AdminAuditEvents
                .Where(x => x.CreatedAtUtc < cutoffUtc)
                .ExecuteDeleteAsync(cancellationToken)
                .ConfigureAwait(false);

            LogAuditRetentionCompleted(_logger, cutoffUtc, deletedCount);
            return deletedCount;
        }
        catch (Exception ex)
        {
            LogAuditRetentionFailed(_logger, ex, cutoffUtc);
            throw;
        }
    }

    [LoggerMessage(
        EventId = 1711,
        Level = LogLevel.Information,
        Message = "Audit retention purge completed. CutoffUtc={CutoffUtc} DeletedCount={DeletedCount}")]
    private static partial void LogAuditRetentionCompleted(
        ILogger logger,
        DateTimeOffset cutoffUtc,
        int deletedCount);

    [LoggerMessage(
        EventId = 1712,
        Level = LogLevel.Error,
        Message = "Audit retention purge failed. Code=" + AuditErrorCodes.RetentionCommandFailed + " CutoffUtc={CutoffUtc}")]
    private static partial void LogAuditRetentionFailed(
        ILogger logger,
        Exception exception,
        DateTimeOffset cutoffUtc);
}
