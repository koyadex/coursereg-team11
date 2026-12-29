using CourseReg.Contracts.Audit;
using CourseReg.Modules.Audit.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CourseReg.Modules.Audit.Infrastructure.Persistence.Configurations;

// Cấu hình bảng admin_audit_event chuẩn snake_case số ít cho PostgreSQL 17.
internal sealed class AdminAuditEventConfiguration : IEntityTypeConfiguration<AdminAuditEvent>
{
    public void Configure(EntityTypeBuilder<AdminAuditEvent> builder)
    {
        builder.ToTable("admin_audit_event", table =>
        {
            table.HasCheckConstraint(
                "CK_admin_audit_event_outcome",
                "outcome IN ('Succeeded', 'Failed')");
            table.HasCheckConstraint(
                "CK_admin_audit_event_action_not_blank",
                "btrim(action) <> ''");
            table.HasCheckConstraint(
                "CK_admin_audit_event_target_type_not_blank",
                "btrim(target_type) <> ''");
            table.HasCheckConstraint(
                "CK_admin_audit_event_target_id_not_blank",
                "btrim(target_id) <> ''");
            table.HasCheckConstraint(
                "CK_admin_audit_event_correlation_id_not_blank",
                "btrim(correlation_id) <> ''");
            table.HasCheckConstraint(
                "CK_admin_audit_event_failure_code_consistency",
                "(outcome = 'Succeeded' AND failure_code IS NULL) OR (outcome = 'Failed')");
        });

        builder.HasKey(x => x.Id).HasName("PK_admin_audit_event");

        builder.Property(x => x.Id)
            .HasColumnName("admin_audit_event_id");

        builder.Property(x => x.ActorId)
            .HasColumnName("actor_id")
            .IsRequired();

        builder.Property(x => x.Action)
            .HasColumnName("action")
            .HasMaxLength(AdminAuditEntry.ActionMaxLength)
            .IsRequired();

        builder.Property(x => x.TargetType)
            .HasColumnName("target_type")
            .HasMaxLength(AdminAuditEntry.TargetTypeMaxLength)
            .IsRequired();

        builder.Property(x => x.TargetId)
            .HasColumnName("target_id")
            .HasMaxLength(AdminAuditEntry.TargetIdMaxLength)
            .IsRequired();

        builder.Property(x => x.Outcome)
            .HasColumnName("outcome")
            .HasConversion<string>()
            .HasMaxLength(16)
            .IsRequired();

        builder.Property(x => x.FailureCode)
            .HasColumnName("failure_code")
            .HasMaxLength(AdminAuditEntry.FailureCodeMaxLength);

        builder.Property(x => x.CorrelationId)
            .HasColumnName("correlation_id")
            .HasMaxLength(AdminAuditEntry.CorrelationIdMaxLength)
            .IsRequired();

        builder.Property(x => x.CreatedAtUtc)
            .HasColumnName("created_at_utc")
            .IsRequired();

        // Index phục vụ lệnh bảo trì retention 90 ngày (range scan theo created_at_utc).
        builder.HasIndex(x => x.CreatedAtUtc)
            .HasDatabaseName("IX_admin_audit_event_created_at_utc");

        // Composite index phục vụ truy vết audit theo đối tượng mục tiêu và thứ tự thời gian.
        builder.HasIndex(x => new { x.TargetType, x.TargetId, x.CreatedAtUtc })
            .HasDatabaseName("IX_admin_audit_event_target_type_target_id_created_at_utc");
    }
}
