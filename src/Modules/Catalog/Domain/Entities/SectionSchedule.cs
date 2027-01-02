using CourseReg.Modules.Catalog.Domain.ValueObjects;

namespace CourseReg.Modules.Catalog.Domain.Entities;

// Thực thể buổi học của một lớp học phần; giữ invariant end > start qua Value Object ScheduleSlot.
public sealed class SectionSchedule
{
    public const int RoomCodeMaxLength = 64;

    private SectionSchedule()
    {
    }

    private SectionSchedule(
        Guid id,
        Guid sectionId,
        DayOfWeek dayOfWeek,
        TimeOnly startTime,
        TimeOnly endTime,
        string? roomCode)
    {
        Id = id;
        SectionId = sectionId;
        DayOfWeek = dayOfWeek;
        StartTime = startTime;
        EndTime = endTime;
        RoomCode = roomCode;
    }

    public Guid Id { get; private set; }

    public Guid SectionId { get; private set; }

    public DayOfWeek DayOfWeek { get; private set; }

    public TimeOnly StartTime { get; private set; }

    public TimeOnly EndTime { get; private set; }

    public string? RoomCode { get; private set; }

    public Section? Section { get; private set; }

    public ScheduleSlot Slot => ScheduleSlot.Create(DayOfWeek, StartTime, EndTime);

    public static SectionSchedule Create(
        Guid sectionId,
        ScheduleSlot slot,
        string? roomCode = null,
        Guid? id = null)
    {
        ArgumentNullException.ThrowIfNull(slot);

        Guid scheduleId = id.HasValue ? DomainGuards.EnsureNonEmptyId(id.Value, nameof(id)) : Guid.NewGuid();
        Guid validSectionId = DomainGuards.EnsureNonEmptyId(sectionId, nameof(sectionId));
        string? normalizedRoom = string.IsNullOrWhiteSpace(roomCode)
            ? null
            : DomainGuards.EnsureCode(roomCode, nameof(roomCode), RoomCodeMaxLength);

        return new SectionSchedule(scheduleId, validSectionId, slot.Day, slot.Start, slot.End, normalizedRoom);
    }

    public void UpdateSlot(ScheduleSlot slot, string? roomCode = null)
    {
        ArgumentNullException.ThrowIfNull(slot);

        DayOfWeek = slot.Day;
        StartTime = slot.Start;
        EndTime = slot.End;
        RoomCode = string.IsNullOrWhiteSpace(roomCode)
            ? null
            : DomainGuards.EnsureCode(roomCode, nameof(roomCode), RoomCodeMaxLength);
    }
}
