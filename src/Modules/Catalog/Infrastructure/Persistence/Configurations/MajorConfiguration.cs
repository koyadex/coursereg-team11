using CourseReg.Modules.Catalog.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CourseReg.Modules.Catalog.Infrastructure.Persistence.Configurations;

internal sealed class MajorConfiguration : IEntityTypeConfiguration<Major>
{
    public void Configure(EntityTypeBuilder<Major> builder)
    {
        builder.ToTable("major", table =>
        {
            table.HasCheckConstraint("CK_major_code_not_blank", "btrim(code) <> ''");
            table.HasCheckConstraint("CK_major_name_not_blank", "btrim(name) <> ''");
        });

        builder.HasKey(x => x.Id).HasName("PK_major");

        builder.Property(x => x.Id).HasColumnName("major_id");
        builder.Property(x => x.FacultyId).HasColumnName("faculty_id").IsRequired();
        builder.Property(x => x.Code).HasColumnName("code").HasMaxLength(Major.CodeMaxLength).IsRequired();
        builder.Property(x => x.Name).HasColumnName("name").HasMaxLength(Major.NameMaxLength).IsRequired();
        builder.Property(x => x.IsActive).HasColumnName("is_active").HasDefaultValue(true).IsRequired();
        builder.Property(x => x.CreatedAtUtc).HasColumnName("created_at_utc").IsRequired();

        builder.HasOne(x => x.Faculty)
            .WithMany()
            .HasForeignKey(x => x.FacultyId)
            .HasConstraintName("FK_major_faculty_faculty_id")
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(x => x.Code).IsUnique().HasDatabaseName("UQ_major_code");
        builder.HasIndex(x => x.FacultyId).HasDatabaseName("IX_major_faculty_id");
    }
}
