using CourseReg.Modules.Catalog.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CourseReg.Modules.Catalog.Infrastructure.Persistence.Configurations;

internal sealed class CourseScopeConfiguration : IEntityTypeConfiguration<CourseScope>
{
    public void Configure(EntityTypeBuilder<CourseScope> builder)
    {
        builder.ToTable("course_scope", table =>
        {
            table.HasCheckConstraint(
                "CK_course_scope_type_valid",
                "scope_type IN ('University', 'Faculty', 'Major')");
            table.HasCheckConstraint(
                "CK_course_scope_target_consistency",
                "(scope_type = 'University' AND scope_id IS NULL) OR (scope_type IN ('Faculty', 'Major') AND scope_id IS NOT NULL)");
        });

        builder.HasKey(x => x.Id).HasName("PK_course_scope");

        builder.Property(x => x.Id).HasColumnName("course_scope_id");
        builder.Property(x => x.TermCourseOfferingId).HasColumnName("term_course_offering_id").IsRequired();
        builder.Property(x => x.ScopeType)
            .HasColumnName("scope_type")
            .HasConversion<string>()
            .HasMaxLength(32)
            .IsRequired();
        builder.Property(x => x.ScopeId).HasColumnName("scope_id");

        builder.HasOne(x => x.TermCourseOffering)
            .WithMany(x => x.Scopes)
            .HasForeignKey(x => x.TermCourseOfferingId)
            .HasConstraintName("FK_course_scope_term_course_offering_term_course_offering_id")
            .OnDelete(DeleteBehavior.Restrict);

        // PostgreSQL 15+ NULLS NOT DISTINCT: chặn trùng 2 dòng University scope (scope_id = NULL) trên cùng offering.
        builder.HasIndex(x => new { x.TermCourseOfferingId, x.ScopeType, x.ScopeId })
            .IsUnique()
            .AreNullsDistinct(false)
            .HasDatabaseName("UQ_course_scope_offering_type_scope");

        builder.HasIndex(x => new { x.ScopeType, x.ScopeId, x.TermCourseOfferingId })
            .HasDatabaseName("IX_course_scope_scope_type_scope_id_offering_id");
    }
}
