namespace CourseReg.Modules.Catalog.Domain.Entities;

// Thực thể Ngành đào tạo thuộc một Khoa.
public sealed class Major
{
    public const int CodeMaxLength = 32;
    public const int NameMaxLength = 200;

    private Major()
    {
        Code = string.Empty;
        Name = string.Empty;
    }

    private Major(Guid id, Guid facultyId, string code, string name, bool isActive, DateTimeOffset createdAtUtc)
    {
        Id = id;
        FacultyId = facultyId;
        Code = code;
        Name = name;
        IsActive = isActive;
        CreatedAtUtc = createdAtUtc;
    }

    public Guid Id { get; private set; }

    public Guid FacultyId { get; private set; }

    public string Code { get; private set; }

    public string Name { get; private set; }

    public bool IsActive { get; private set; }

    public DateTimeOffset CreatedAtUtc { get; private set; }

    public Faculty? Faculty { get; private set; }

    public static Major Create(Guid facultyId, string code, string name, DateTimeOffset createdAtUtc, Guid? id = null)
    {
        Guid majorId = id.HasValue ? DomainGuards.EnsureNonEmptyId(id.Value, nameof(id)) : Guid.NewGuid();
        Guid validFacultyId = DomainGuards.EnsureNonEmptyId(facultyId, nameof(facultyId));
        string normalizedCode = DomainGuards.EnsureCode(code, nameof(code), CodeMaxLength);
        string normalizedName = DomainGuards.EnsureName(name, nameof(name), NameMaxLength);

        return new Major(majorId, validFacultyId, normalizedCode, normalizedName, isActive: true, DomainGuards.ToUtc(createdAtUtc));
    }

    public void UpdateDetails(Guid facultyId, string code, string name)
    {
        FacultyId = DomainGuards.EnsureNonEmptyId(facultyId, nameof(facultyId));
        Code = DomainGuards.EnsureCode(code, nameof(code), CodeMaxLength);
        Name = DomainGuards.EnsureName(name, nameof(name), NameMaxLength);
    }

    public void Deactivate() => IsActive = false;

    public void Activate() => IsActive = true;
}
