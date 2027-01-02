using CourseReg.Modules.Catalog.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CourseReg.Modules.Catalog.Infrastructure.Persistence.Configurations;

internal sealed class SectionConfiguration : IEntityTypeConfiguration<Section>
{
    public void Configure(EntityTypeBuilder<Section> builder)
    {
        builder.ToTable("section", table =>
        {
            table.HasCheckConstraint("CK_section_capacity_positive", "capacity > 0");
            table.HasCheckConstraint("CK_section_code_not_blank", "btrim(code) <> ''");
        });

        builder.HasKey(x => x.Id).HasName("PK_section");

        builder.Property(x => x.Id).HasColumnName("section_id");
        builder.Property(x => x.TermCourseOfferingId).HasColumnName("term_course_offering_id").IsRequired();
        builder.Property(x => x.Code).HasColumnName("code").HasMaxLength(Section.CodeMaxLength).IsRequired();
        builder.Property(x => x.InstructorName).HasColumnName("instructor_name").HasMaxLength(Section.InstructorNameMaxLength).IsRequired();
        builder.Property(x => x.RoomCode).HasColumnName("room_code").HasMaxLength(Section.RoomCodeMaxLength).IsRequired();
        builder.Property(x => x.Capacity).HasColumnName("capacity").IsRequired();
        builder.Property(x => x.CreatedAtUtc).HasColumnName("created_at_utc").IsRequired();
        builder.Property(x => x.UpdatedAtUtc).HasColumnName("updated_at_utc").IsRequired();

        builder.HasOne(x => x.TermCourseOffering)
            .WithMany(x => x.Sections)
            .HasForeignKey(x => x.TermCourseOfferingId)
            .HasConstraintName("FK_section_term_course_offering_term_course_offering_id")
            .OnDelete(DeleteBehavior.Restrict);

        builder.Navigation(x => x.Schedules).UsePropertyAccessMode(PropertyAccessMode.Field);

        builder.HasIndex(x => new { x.TermCourseOfferingId, x.Code })
            .IsUnique()
            .HasDatabaseName("UQ_section_term_course_offering_id_code");
    }
}
