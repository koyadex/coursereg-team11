using CourseReg.Modules.Catalog.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CourseReg.Modules.Catalog.Infrastructure.Persistence.Configurations;

internal sealed class PassedCourseConfiguration : IEntityTypeConfiguration<PassedCourse>
{
    public void Configure(EntityTypeBuilder<PassedCourse> builder)
    {
        builder.ToTable("passed_course");

        builder.HasKey(x => x.Id).HasName("PK_passed_course");

        builder.Property(x => x.Id).HasColumnName("passed_course_id");
        builder.Property(x => x.StudentId).HasColumnName("student_id").IsRequired();
        builder.Property(x => x.CourseIdentityId).HasColumnName("course_identity_id").IsRequired();
        builder.Property(x => x.TermId).HasColumnName("term_id").IsRequired();
        builder.Property(x => x.RecordedAtUtc).HasColumnName("recorded_at_utc").IsRequired();

        builder.HasOne(x => x.CourseIdentity)
            .WithMany()
            .HasForeignKey(x => x.CourseIdentityId)
            .HasConstraintName("FK_passed_course_course_identity_course_identity_id")
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(x => new { x.StudentId, x.CourseIdentityId, x.TermId })
            .IsUnique()
            .HasDatabaseName("UQ_passed_course_student_course_term");

        builder.HasIndex(x => x.CourseIdentityId).HasDatabaseName("IX_passed_course_course_identity_id");
        builder.HasIndex(x => x.TermId).HasDatabaseName("IX_passed_course_term_id");
    }
}
