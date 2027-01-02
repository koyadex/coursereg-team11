using CourseReg.Modules.Catalog.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CourseReg.Modules.Catalog.Infrastructure.Persistence.Configurations;

internal sealed class FacultyConfiguration : IEntityTypeConfiguration<Faculty>
{
    public void Configure(EntityTypeBuilder<Faculty> builder)
    {
        builder.ToTable("faculty", table =>
        {
            table.HasCheckConstraint("CK_faculty_code_not_blank", "btrim(code) <> ''");
            table.HasCheckConstraint("CK_faculty_name_not_blank", "btrim(name) <> ''");
        });

        builder.HasKey(x => x.Id).HasName("PK_faculty");

        builder.Property(x => x.Id).HasColumnName("faculty_id");
        builder.Property(x => x.Code).HasColumnName("code").HasMaxLength(Faculty.CodeMaxLength).IsRequired();
        builder.Property(x => x.Name).HasColumnName("name").HasMaxLength(Faculty.NameMaxLength).IsRequired();
        builder.Property(x => x.IsActive).HasColumnName("is_active").HasDefaultValue(true).IsRequired();
        builder.Property(x => x.CreatedAtUtc).HasColumnName("created_at_utc").IsRequired();

        builder.HasIndex(x => x.Code).IsUnique().HasDatabaseName("UQ_faculty_code");
    }
}
