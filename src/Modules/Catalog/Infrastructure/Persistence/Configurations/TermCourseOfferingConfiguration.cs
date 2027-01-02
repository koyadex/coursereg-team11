using CourseReg.Modules.Catalog.Domain.Entities;
using CourseReg.Modules.Catalog.Domain.ValueObjects;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CourseReg.Modules.Catalog.Infrastructure.Persistence.Configurations;

internal sealed class TermCourseOfferingConfiguration : IEntityTypeConfiguration<TermCourseOffering>
{
    public void Configure(EntityTypeBuilder<TermCourseOffering> builder)
    {
        builder.ToTable("term_course_offering", table =>
        {
            table.HasCheckConstraint("CK_term_course_offering_credits_positive", "credits > 0");
            table.HasCheckConstraint("CK_term_course_offering_course_code_not_blank", "btrim(course_code) <> ''");
        });

        builder.HasKey(x => x.Id).HasName("PK_term_course_offering");

        builder.Property(x => x.Id).HasColumnName("term_course_offering_id");
        builder.Property(x => x.TermId).HasColumnName("term_id").IsRequired();
        builder.Property(x => x.CourseIdentityId).HasColumnName("course_identity_id").IsRequired();
        builder.Property(x => x.CourseCode).HasColumnName("course_code").HasMaxLength(TermCourseOffering.CodeMaxLength).IsRequired();
        builder.Property(x => x.CourseName).HasColumnName("course_name").HasMaxLength(TermCourseOffering.NameMaxLength).IsRequired();
        builder.Property(x => x.Credits)
            .HasColumnName("credits")
            .HasConversion(credits => credits.Value, value => Credits.Create(value))
            .IsRequired();
        builder.Property(x => x.ImportBatchId).HasColumnName("import_batch_id");
        builder.Property(x => x.CreatedAtUtc).HasColumnName("created_at_utc").IsRequired();

        builder.HasOne(x => x.CourseIdentity)
            .WithMany()
            .HasForeignKey(x => x.CourseIdentityId)
            .HasConstraintName("FK_term_course_offering_course_identity_course_identity_id")
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.ImportBatch)
            .WithMany()
            .HasForeignKey(x => x.ImportBatchId)
            .HasConstraintName("FK_term_course_offering_l2_import_batch_import_batch_id")
            .OnDelete(DeleteBehavior.Restrict);

        builder.Navigation(x => x.Scopes).UsePropertyAccessMode(PropertyAccessMode.Field);
        builder.Navigation(x => x.Sections).UsePropertyAccessMode(PropertyAccessMode.Field);

        builder.HasIndex(x => new { x.TermId, x.CourseIdentityId })
            .IsUnique()
            .HasDatabaseName("UQ_term_course_offering_term_id_course_identity_id");

        builder.HasIndex(x => new { x.TermId, x.CourseCode })
            .HasDatabaseName("IX_term_course_offering_term_id_course_code");

        builder.HasIndex(x => x.CourseIdentityId).HasDatabaseName("IX_term_course_offering_course_identity_id");
        builder.HasIndex(x => x.ImportBatchId).HasDatabaseName("IX_term_course_offering_import_batch_id");
    }
}
