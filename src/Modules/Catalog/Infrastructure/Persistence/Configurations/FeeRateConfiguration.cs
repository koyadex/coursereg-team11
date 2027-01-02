using CourseReg.Modules.Catalog.Domain.Entities;
using CourseReg.Modules.Catalog.Domain.ValueObjects;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CourseReg.Modules.Catalog.Infrastructure.Persistence.Configurations;

internal sealed class FeeRateConfiguration : IEntityTypeConfiguration<FeeRate>
{
    public void Configure(EntityTypeBuilder<FeeRate> builder)
    {
        builder.ToTable("fee_rate", table =>
        {
            table.HasCheckConstraint("CK_fee_rate_non_negative", "amount_per_credit_vnd >= 0");
            table.HasCheckConstraint("CK_fee_rate_source_version_not_blank", "btrim(source_version) <> ''");
        });

        builder.HasKey(x => x.Id).HasName("PK_fee_rate");

        builder.Property(x => x.Id).HasColumnName("fee_rate_id");
        builder.Property(x => x.SchoolYearId).HasColumnName("school_year_id").IsRequired();
        builder.Property(x => x.AmountPerCredit)
            .HasColumnName("amount_per_credit_vnd")
            .HasColumnType("numeric(18,0)")
            .HasConversion(money => money.AmountVnd, value => Money.Create(value))
            .IsRequired();
        builder.Property(x => x.SourceVersion).HasColumnName("source_version").HasMaxLength(FeeRate.SourceVersionMaxLength).IsRequired();
        builder.Property(x => x.ImportBatchId).HasColumnName("import_batch_id");
        builder.Property(x => x.CreatedAtUtc).HasColumnName("created_at_utc").IsRequired();

        builder.HasOne(x => x.ImportBatch)
            .WithMany()
            .HasForeignKey(x => x.ImportBatchId)
            .HasConstraintName("FK_fee_rate_l2_import_batch_import_batch_id")
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(x => new { x.SchoolYearId, x.SourceVersion })
            .IsUnique()
            .HasDatabaseName("UQ_fee_rate_school_year_id_source_version");

        builder.HasIndex(x => x.ImportBatchId).HasDatabaseName("IX_fee_rate_import_batch_id");
    }
}
