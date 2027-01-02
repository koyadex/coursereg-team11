using CourseReg.Modules.Catalog.Domain.ValueObjects;

namespace CourseReg.Modules.Catalog.Domain.Entities;

// Thực thể học phần mở trong một học kỳ cụ thể, mang tên và số tín chỉ áp dụng cho học kỳ đó.
public sealed class TermCourseOffering
{
    public const int CodeMaxLength = 32;
    public const int NameMaxLength = 200;

    private readonly List<CourseScope> _scopes = [];
    private readonly List<Section> _sections = [];

    private TermCourseOffering()
    {
        CourseCode = string.Empty;
        CourseName = string.Empty;
        Credits = Credits.Create(1);
    }

    private TermCourseOffering(
        Guid id,
        Guid termId,
        Guid courseIdentityId,
        string courseCode,
        string courseName,
        Credits credits,
        Guid? importBatchId,
        DateTimeOffset createdAtUtc)
    {
        Id = id;
        TermId = termId;
        CourseIdentityId = courseIdentityId;
        CourseCode = courseCode;
        CourseName = courseName;
        Credits = credits;
        ImportBatchId = importBatchId;
        CreatedAtUtc = createdAtUtc;
    }

    public Guid Id { get; private set; }

    public Guid TermId { get; private set; }

    public Guid CourseIdentityId { get; private set; }

    public string CourseCode { get; private set; }

    public string CourseName { get; private set; }

    public Credits Credits { get; private set; }

    public Guid? ImportBatchId { get; private set; }

    public DateTimeOffset CreatedAtUtc { get; private set; }

    public CourseIdentity? CourseIdentity { get; private set; }

    public L2ImportBatch? ImportBatch { get; private set; }

    public IReadOnlyCollection<CourseScope> Scopes => _scopes.AsReadOnly();

    public IReadOnlyCollection<Section> Sections => _sections.AsReadOnly();

    public static TermCourseOffering Create(
        Guid termId,
        Guid courseIdentityId,
        string courseCode,
        string courseName,
        Credits credits,
        DateTimeOffset createdAtUtc,
        Guid? importBatchId = null,
        Guid? id = null)
    {
        ArgumentNullException.ThrowIfNull(credits);

        Guid offeringId = id.HasValue ? DomainGuards.EnsureNonEmptyId(id.Value, nameof(id)) : Guid.NewGuid();
        Guid validTermId = DomainGuards.EnsureNonEmptyId(termId, nameof(termId));
        Guid validCourseId = DomainGuards.EnsureNonEmptyId(courseIdentityId, nameof(courseIdentityId));
        Guid? validBatchId = importBatchId.HasValue
            ? DomainGuards.EnsureNonEmptyId(importBatchId.Value, nameof(importBatchId))
            : null;

        return new TermCourseOffering(
            offeringId,
            validTermId,
            validCourseId,
            DomainGuards.EnsureCode(courseCode, nameof(courseCode), CodeMaxLength),
            DomainGuards.EnsureName(courseName, nameof(courseName), NameMaxLength),
            credits,
            validBatchId,
            DomainGuards.ToUtc(createdAtUtc));
    }

    public void UpdateDetails(string courseName, Credits credits)
    {
        ArgumentNullException.ThrowIfNull(credits);

        CourseName = DomainGuards.EnsureName(courseName, nameof(courseName), NameMaxLength);
        Credits = credits;
    }
}
