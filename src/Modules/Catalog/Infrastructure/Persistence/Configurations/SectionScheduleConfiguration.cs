using CourseReg.Modules.Catalog.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CourseReg.Modules.Catalog.Infrastructure.Persistence.Configurations;

internal sealed class SectionScheduleConfiguration : IEntityTypeConfiguration<SectionSchedule>
{
    public void Configure(EntityTypeBuilder<SectionSchedule> builder)
    {
        builder.ToTable("section_schedule", table =>
        {
            table.HasCheckConstraint("CK_section_schedule_day_valid", "day_of_week >= 0 AND day_of_week <= 6");
            table.HasCheckConstraint("CK_section_schedule_time_range", "start_time < end_time");
        });

        builder.HasKey(x => x.Id).HasName("PK_section_schedule");

        builder.Property(x => x.Id).HasColumnName("section_schedule_id");
        builder.Property(x => x.SectionId).HasColumnName("section_id").IsRequired();
        builder.Property(x => x.DayOfWeek).HasColumnName("day_of_week").HasConversion<int>().IsRequired();
        builder.Property(x => x.StartTime).HasColumnName("start_time").IsRequired();
        builder.Property(x => x.EndTime).HasColumnName("end_time").IsRequired();
        builder.Property(x => x.RoomCode).HasColumnName("room_code").HasMaxLength(SectionSchedule.RoomCodeMaxLength);

        builder.Ignore(x => x.Slot);

        builder.HasOne(x => x.Section)
            .WithMany(x => x.Schedules)
            .HasForeignKey(x => x.SectionId)
            .HasConstraintName("FK_section_schedule_section_section_id")
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(x => new { x.SectionId, x.DayOfWeek, x.StartTime, x.EndTime })
            .HasDatabaseName("IX_section_schedule_section_id_day_start_end");
    }
}
