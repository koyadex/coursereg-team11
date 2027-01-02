using CourseReg.Modules.Catalog.Domain.ValueObjects;

namespace CourseReg.Modules.Catalog.Domain.Entities;

// Thực thể định danh học phần ổn định xuyên suốt các học kỳ (phục vụ tiên quyết và lịch sử).
public sealed class CourseIdentity
{
    public const int CodeMaxLength = 32;
    public const int NameMaxLength = 200;

    private CourseIdentity()
    {
        Code = string.Empty;
        DefaultName = string.Empty;
        DefaultCredits = Credits.Create(1);
    }

    private CourseIdentity(
        Guid id,
        string code,
        string defaultName,
        Credits defaultCredits,
        Guid managingFacultyId,
        bool isActive,
        DateTimeOffset createdAtUtc)
    {
        Id = id;
        Code = code;
        DefaultName = defaultName;
        DefaultCredits = defaultCredits;
        ManagingFacultyId = managingFacultyId;
        IsActive = isActive;
        CreatedAtUtc = createdAtUtc;
    }

    public Guid Id { get; private set; }

    public string Code { get; private set; }

    public string DefaultName { get; private set; }

    public Credits DefaultCredits { get; private set; }

    public Guid ManagingFacultyId { get; private set; }

    public bool IsActive { get; private set; }

    public DateTimeOffset CreatedAtUtc { get; private set; }

    public Faculty? ManagingFaculty { get; private set; }

    public static CourseIdentity Create(
        string code,
        string defaultName,
        Credits defaultCredits,
        Guid managingFacultyId,
        DateTimeOffset createdAtUtc,
        Guid? id = null)
    {
        ArgumentNullException.ThrowIfNull(defaultCredits);

        Guid courseId = id.HasValue ? DomainGuards.EnsureNonEmptyId(id.Value, nameof(id)) : Guid.NewGuid();
        string normalizedCode = DomainGuards.EnsureCode(code, nameof(code), CodeMaxLength);
        string normalizedName = DomainGuards.EnsureName(defaultName, nameof(defaultName), NameMaxLength);
        Guid validFacultyId = DomainGuards.EnsureNonEmptyId(managingFacultyId, nameof(managingFacultyId));

        return new CourseIdentity(
            courseId,
            normalizedCode,
            normalizedName,
            defaultCredits,
            validFacultyId,
            isActive: true,
            DomainGuards.ToUtc(createdAtUtc));
    }

    public void UpdateDetails(string defaultName, Credits defaultCredits, Guid managingFacultyId)
    {
        ArgumentNullException.ThrowIfNull(defaultCredits);

        DefaultName = DomainGuards.EnsureName(defaultName, nameof(defaultName), NameMaxLength);
        DefaultCredits = defaultCredits;
        ManagingFacultyId = DomainGuards.EnsureNonEmptyId(managingFacultyId, nameof(managingFacultyId));
    }

    public void Deactivate() => IsActive = false;

    public void Activate() => IsActive = true;
}
