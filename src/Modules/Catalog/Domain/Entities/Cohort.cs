namespace CourseReg.Modules.Catalog.Domain.Entities;

// Thực thể Khóa tuyển sinh gắn năm nhập học rõ ràng để tính phí dự kiến (Q-02).
public sealed class Cohort
{
    public const int CodeMaxLength = 32;
    public const int NameMaxLength = 100;
    public const int MinEntryYear = 1900;
    public const int MaxEntryYear = 2100;

    private Cohort()
    {
        Code = string.Empty;
        Name = string.Empty;
    }

    private Cohort(Guid id, string code, string name, int entryYear, DateTimeOffset createdAtUtc)
    {
        Id = id;
        Code = code;
        Name = name;
        EntryYear = entryYear;
        CreatedAtUtc = createdAtUtc;
    }

    public Guid Id { get; private set; }

    public string Code { get; private set; }

    public string Name { get; private set; }

    public int EntryYear { get; private set; }

    public DateTimeOffset CreatedAtUtc { get; private set; }

    public static Cohort Create(string code, string name, int entryYear, DateTimeOffset createdAtUtc, Guid? id = null)
    {
        Guid cohortId = id.HasValue ? DomainGuards.EnsureNonEmptyId(id.Value, nameof(id)) : Guid.NewGuid();
        string normalizedCode = DomainGuards.EnsureCode(code, nameof(code), CodeMaxLength);
        string normalizedName = DomainGuards.EnsureName(name, nameof(name), NameMaxLength);
        ValidateEntryYear(entryYear);

        return new Cohort(cohortId, normalizedCode, normalizedName, entryYear, DomainGuards.ToUtc(createdAtUtc));
    }

    public void UpdateDetails(string code, string name, int entryYear)
    {
        Code = DomainGuards.EnsureCode(code, nameof(code), CodeMaxLength);
        Name = DomainGuards.EnsureName(name, nameof(name), NameMaxLength);
        ValidateEntryYear(entryYear);
        EntryYear = entryYear;
    }

    private static void ValidateEntryYear(int entryYear)
    {
        if (entryYear is < MinEntryYear or > MaxEntryYear)
        {
            throw new CatalogDomainException(
                CatalogErrorCodes.InvalidEntryYear,
                $"Entry year must be between {MinEntryYear} and {MaxEntryYear}.");
        }
    }
}
