using CourseReg.Modules.Catalog.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CourseReg.Modules.Catalog.Infrastructure.Persistence.Configurations;

internal sealed class CohortConfiguration : IEntityTypeConfiguration<Cohort>
{
    public void Configure(EntityTypeBuilder<Cohort> builder)
    {
        builder.ToTable("cohort", table =>
        {
            table.HasCheckConstraint("CK_cohort_code_not_blank", "btrim(code) <> ''");
            table.HasCheckConstraint("CK_cohort_name_not_blank", "btrim(name) <> ''");
            table.HasCheckConstraint("CK_cohort_entry_year_valid", "entry_year >= 1900 AND entry_year <= 2100");
        });

        builder.HasKey(x => x.Id).HasName("PK_cohort");

        builder.Property(x => x.Id).HasColumnName("cohort_id");
        builder.Property(x => x.Code).HasColumnName("code").HasMaxLength(Cohort.CodeMaxLength).IsRequired();
        builder.Property(x => x.Name).HasColumnName("name").HasMaxLength(Cohort.NameMaxLength).IsRequired();
        builder.Property(x => x.EntryYear).HasColumnName("entry_year").IsRequired();
        builder.Property(x => x.CreatedAtUtc).HasColumnName("created_at_utc").IsRequired();

        builder.HasIndex(x => x.Code).IsUnique().HasDatabaseName("UQ_cohort_code");
    }
}
