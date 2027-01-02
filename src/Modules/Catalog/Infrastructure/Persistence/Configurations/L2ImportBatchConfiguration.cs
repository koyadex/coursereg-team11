using CourseReg.Modules.Catalog.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CourseReg.Modules.Catalog.Infrastructure.Persistence.Configurations;

internal sealed class L2ImportBatchConfiguration : IEntityTypeConfiguration<L2ImportBatch>
{
    public void Configure(EntityTypeBuilder<L2ImportBatch> builder)
    {
        builder.ToTable("l2_import_batch", table =>
        {
            table.HasCheckConstraint("CK_l2_import_batch_status", "status IN ('Staged', 'Active', 'Rejected')");
            table.HasCheckConstraint("CK_l2_import_batch_checksum_len", "char_length(checksum_sha256) = 64");
        });

        builder.HasKey(x => x.Id).HasName("PK_l2_import_batch");

        builder.Property(x => x.Id).HasColumnName("l2_import_batch_id");
        builder.Property(x => x.TermId).HasColumnName("term_id").IsRequired();
        builder.Property(x => x.SourceVersion).HasColumnName("source_version").HasMaxLength(L2ImportBatch.SourceVersionMaxLength).IsRequired();
        builder.Property(x => x.ChecksumSha256).HasColumnName("checksum_sha256").HasMaxLength(L2ImportBatch.ChecksumMaxLength).IsRequired();
        builder.Property(x => x.Status)
            .HasColumnName("status")
            .HasConversion<string>()
            .HasMaxLength(32)
            .IsRequired();
        builder.Property(x => x.ValidationSummary).HasColumnName("validation_summary").HasMaxLength(L2ImportBatch.ValidationSummaryMaxLength);
        builder.Property(x => x.CreatedAtUtc).HasColumnName("created_at_utc").IsRequired();
        builder.Property(x => x.ActivatedAtUtc).HasColumnName("activated_at_utc");
        builder.Property(x => x.RejectedAtUtc).HasColumnName("rejected_at_utc");

        builder.HasIndex(x => new { x.TermId, x.SourceVersion })
            .IsUnique()
            .HasDatabaseName("UQ_l2_import_batch_term_id_source_version");

        builder.HasIndex(x => new { x.TermId, x.Status })
            .HasDatabaseName("IX_l2_import_batch_term_id_status");
    }
}
