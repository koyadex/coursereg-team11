using CourseReg.Modules.Audit.Domain;
using Microsoft.EntityFrameworkCore;

namespace CourseReg.Modules.Audit.Infrastructure.Persistence;

// DbContext riêng của module Audit; chặn Modify/Delete qua change tracker để bảo toàn tính chất append-only.
public sealed class AuditDbContext : DbContext
{
    public const string MigrationsHistoryTableName = "__ef_migrations_history_audit";

    public AuditDbContext(DbContextOptions<AuditDbContext> options)
        : base(options)
    {
    }

    public DbSet<AdminAuditEvent> AdminAuditEvents => Set<AdminAuditEvent>();

    public override int SaveChanges(bool acceptAllChangesOnSuccess)
    {
        EnsureAppendOnly();
        return base.SaveChanges(acceptAllChangesOnSuccess);
    }

    public override Task<int> SaveChangesAsync(
        bool acceptAllChangesOnSuccess,
        CancellationToken cancellationToken = default)
    {
        EnsureAppendOnly();
        return base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AuditDbContext).Assembly);
    }

    // Chỉ lệnh bảo trì retention (ExecuteDeleteAsync) mới được xóa bản ghi quá 90 ngày; mọi mutation qua EF tracker đều bị chặn.
    private void EnsureAppendOnly()
    {
        bool hasMutation = ChangeTracker.Entries<AdminAuditEvent>()
            .Any(entry => entry.State is EntityState.Modified or EntityState.Deleted);

        if (hasMutation)
        {
            throw new InvalidOperationException(
                "Admin audit events are append-only and cannot be modified or deleted through the change tracker.");
        }
    }
}
