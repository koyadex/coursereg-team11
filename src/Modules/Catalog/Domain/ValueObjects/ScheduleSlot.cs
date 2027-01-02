using System.Diagnostics.CodeAnalysis;

namespace CourseReg.Modules.Catalog.Domain.ValueObjects;

// Value Object bất biến biểu diễn một buổi học theo thứ và khung giờ [Start, End); chạm biên không xung đột (Q-05).
public sealed record ScheduleSlot
{
    private ScheduleSlot(DayOfWeek day, TimeOnly start, TimeOnly end)
    {
        Day = day;
        Start = start;
        End = end;
    }

    public DayOfWeek Day { get; }

    public TimeOnly Start { get; }

    public TimeOnly End { get; }

    public static ScheduleSlot Create(DayOfWeek day, TimeOnly start, TimeOnly end)
    {
        if (!Enum.IsDefined(day))
        {
            throw new CatalogDomainException(
                CatalogErrorCodes.InvalidScheduleSlot,
                "Day of week is invalid.");
        }

        if (end <= start)
        {
            throw new CatalogDomainException(
                CatalogErrorCodes.InvalidScheduleSlot,
                "Schedule slot end time must be strictly greater than start time.");
        }

        return new ScheduleSlot(day, start, end);
    }

    public static bool TryCreate(
        DayOfWeek day,
        TimeOnly start,
        TimeOnly end,
        [NotNullWhen(true)] out ScheduleSlot? slot)
    {
        if (!Enum.IsDefined(day) || end <= start)
        {
            slot = null;
            return false;
        }

        slot = new ScheduleSlot(day, start, end);
        return true;
    }

    // Hai buổi cùng thứ xung đột khi giao nhau thật sự; chạm biên (End == other.Start) được coi là hợp lệ.
    public bool OverlapsWith(ScheduleSlot other)
    {
        ArgumentNullException.ThrowIfNull(other);
        return Day == other.Day && Start < other.End && other.Start < End;
    }
}
