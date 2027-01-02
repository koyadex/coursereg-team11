namespace CourseReg.Modules.Catalog.Domain.Entities;

// Thực thể lớp học phần thuộc một TermCourseOffering; giữ sức chứa > 0 và tập buổi học.
public sealed class Section
{
    public const int CodeMaxLength = 32;
    public const int InstructorNameMaxLength = 150;
    public const int RoomCodeMaxLength = 64;

    private readonly List<SectionSchedule> _schedules = [];

    private Section()
    {
        Code = string.Empty;
        InstructorName = string.Empty;
        RoomCode = string.Empty;
    }

    private Section(
        Guid id,
        Guid termCourseOfferingId,
        string code,
        string instructorName,
        string roomCode,
        int capacity,
        DateTimeOffset createdAtUtc,
        DateTimeOffset updatedAtUtc)
    {
        Id = id;
        TermCourseOfferingId = termCourseOfferingId;
        Code = code;
        InstructorName = instructorName;
        RoomCode = roomCode;
        Capacity = capacity;
        CreatedAtUtc = createdAtUtc;
        UpdatedAtUtc = updatedAtUtc;
    }

    public Guid Id { get; private set; }

    public Guid TermCourseOfferingId { get; private set; }

    public string Code { get; private set; }

    public string InstructorName { get; private set; }

    public string RoomCode { get; private set; }

    public int Capacity { get; private set; }

    public DateTimeOffset CreatedAtUtc { get; private set; }

    public DateTimeOffset UpdatedAtUtc { get; private set; }

    public TermCourseOffering? TermCourseOffering { get; private set; }

    public IReadOnlyCollection<SectionSchedule> Schedules => _schedules.AsReadOnly();

    public static Section Create(
        Guid termCourseOfferingId,
        string code,
        string instructorName,
        string roomCode,
        int capacity,
        DateTimeOffset createdAtUtc,
        Guid? id = null)
    {
        Guid sectionId = id.HasValue ? DomainGuards.EnsureNonEmptyId(id.Value, nameof(id)) : Guid.NewGuid();
        Guid validOfferingId = DomainGuards.EnsureNonEmptyId(termCourseOfferingId, nameof(termCourseOfferingId));
        ValidateCapacity(capacity);
        DateTimeOffset utcNow = DomainGuards.ToUtc(createdAtUtc);

        return new Section(
            sectionId,
            validOfferingId,
            DomainGuards.EnsureCode(code, nameof(code), CodeMaxLength),
            DomainGuards.EnsureName(instructorName, nameof(instructorName), InstructorNameMaxLength),
            DomainGuards.EnsureCode(roomCode, nameof(roomCode), RoomCodeMaxLength),
            capacity,
            utcNow,
            utcNow);
    }

    public void UpdateDetails(string instructorName, string roomCode, int capacity, DateTimeOffset updatedAtUtc)
    {
        ValidateCapacity(capacity);

        InstructorName = DomainGuards.EnsureName(instructorName, nameof(instructorName), InstructorNameMaxLength);
        RoomCode = DomainGuards.EnsureCode(roomCode, nameof(roomCode), RoomCodeMaxLength);
        Capacity = capacity;
        UpdatedAtUtc = DomainGuards.ToUtc(updatedAtUtc);
    }

    private static void ValidateCapacity(int capacity)
    {
        if (capacity <= 0)
        {
            throw new CatalogDomainException(
                CatalogErrorCodes.InvalidCapacity,
                "Section capacity must be greater than zero.");
        }
    }
}
