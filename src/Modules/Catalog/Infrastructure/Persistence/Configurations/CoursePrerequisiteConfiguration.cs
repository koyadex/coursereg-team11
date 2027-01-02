using CourseReg.Modules.Catalog.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CourseReg.Modules.Catalog.Infrastructure.Persistence.Configurations;

internal sealed class CoursePrerequisiteConfiguration : IEntityTypeConfiguration<CoursePrerequisite>
{
    public void Configure(EntityTypeBuilder<CoursePrerequisite> builder)
    {
        builder.ToTable("course_prerequisite", table =>
        {
            table.HasCheckConstraint(
                "CK_course_prerequisite_not_self",
                "course_identity_id <> prerequisite_course_id");
        });

        builder.HasKey(x => x.Id).HasName("PK_course_prerequisite");

        builder.Property(x => x.Id).HasColumnName("course_prerequisite_id");
        builder.Property(x => x.CourseIdentityId).HasColumnName("course_identity_id").IsRequired();
        builder.Property(x => x.PrerequisiteCourseId).HasColumnName("prerequisite_course_id").IsRequired();
        builder.Property(x => x.CreatedAtUtc).HasColumnName("created_at_utc").IsRequired();

        builder.HasOne(x => x.CourseIdentity)
            .WithMany()
            .HasForeignKey(x => x.CourseIdentityId)
            .HasConstraintName("FK_course_prerequisite_course_identity_course_identity_id")
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.PrerequisiteCourse)
            .WithMany()
            .HasForeignKey(x => x.PrerequisiteCourseId)
            .HasConstraintName("FK_course_prerequisite_course_identity_prerequisite_course_id")
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(x => new { x.CourseIdentityId, x.PrerequisiteCourseId })
            .IsUnique()
            .HasDatabaseName("UQ_course_prerequisite_pair");

        builder.HasIndex(x => x.PrerequisiteCourseId)
            .HasDatabaseName("IX_course_prerequisite_prerequisite_course_id");
    }
}
