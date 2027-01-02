namespace CourseReg.Modules.Catalog.Domain.Entities;

// Thực thể Khoa đào tạo; dùng private constructor và factory method để bảo vệ invariant.
public sealed class Faculty
{
    public const int CodeMaxLength = 32;
    public const int NameMaxLength = 200;

    private Faculty()
    {
        Code = string.Empty;
        Name = string.Empty;
    }

    private Faculty(Guid id, string code, string name, bool isActive, DateTimeOffset createdAtUtc)
    {
        Id = id;
        Code = code;
        Name = name;
        IsActive = isActive;
        CreatedAtUtc = createdAtUtc;
    }

    public Guid Id { get; private set; }

    public string Code { get; private set; }

    public string Name { get; private set; }

    public bool IsActive { get; private set; }

    public DateTimeOffset CreatedAtUtc { get; private set; }

    public static Faculty Create(string code, string name, DateTimeOffset createdAtUtc, Guid? id = null)
    {
        Guid facultyId = id.HasValue ? DomainGuards.EnsureNonEmptyId(id.Value, nameof(id)) : Guid.NewGuid();
        string normalizedCode = DomainGuards.EnsureCode(code, nameof(code), CodeMaxLength);
        string normalizedName = DomainGuards.EnsureName(name, nameof(name), NameMaxLength);

        return new Faculty(facultyId, normalizedCode, normalizedName, isActive: true, DomainGuards.ToUtc(createdAtUtc));
    }

    public void UpdateDetails(string code, string name)
    {
        Code = DomainGuards.EnsureCode(code, nameof(code), CodeMaxLength);
        Name = DomainGuards.EnsureName(name, nameof(name), NameMaxLength);
    }

    public void Deactivate() => IsActive = false;

    public void Activate() => IsActive = true;
}
