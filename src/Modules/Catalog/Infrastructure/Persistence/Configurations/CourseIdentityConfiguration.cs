using CourseReg.Modules.Catalog.Domain.Entities;
using CourseReg.Modules.Catalog.Domain.ValueObjects;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CourseReg.Modules.Catalog.Infrastructure.Persistence.Configurations;

internal sealed class CourseIdentityConfiguration : IEntityTypeConfiguration<CourseIdentity>
{
    public void Configure(EntityTypeBuilder<CourseIdentity> builder)
    {
        builder.ToTable("course_identity", table =>
        {
            table.HasCheckConstraint("CK_course_identity_credits_positive", "default_credits > 0");
            table.HasCheckConstraint("CK_course_identity_code_not_blank", "btrim(code) <> ''");
        });

        builder.HasKey(x => x.Id).HasName("PK_course_identity");

        builder.Property(x => x.Id).HasColumnName("course_identity_id");
        builder.Property(x => x.Code).HasColumnName("code").HasMaxLength(CourseIdentity.CodeMaxLength).IsRequired();
        builder.Property(x => x.DefaultName).HasColumnName("default_name").HasMaxLength(CourseIdentity.NameMaxLength).IsRequired();
        builder.Property(x => x.DefaultCredits)
            .HasColumnName("default_credits")
            .HasConversion(credits => credits.Value, value => Credits.Create(value))
            .IsRequired();
        builder.Property(x => x.ManagingFacultyId).HasColumnName("managing_faculty_id").IsRequired();
        builder.Property(x => x.IsActive).HasColumnName("is_active").HasDefaultValue(true).IsRequired();
        builder.Property(x => x.CreatedAtUtc).HasColumnName("created_at_utc").IsRequired();

        builder.HasOne(x => x.ManagingFaculty)
            .WithMany()
            .HasForeignKey(x => x.ManagingFacultyId)
            .HasConstraintName("FK_course_identity_faculty_managing_faculty_id")
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(x => x.Code).IsUnique().HasDatabaseName("UQ_course_identity_code");
        builder.HasIndex(x => x.ManagingFacultyId).HasDatabaseName("IX_course_identity_managing_faculty_id");
    }
}
