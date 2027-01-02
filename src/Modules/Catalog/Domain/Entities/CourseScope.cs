namespace CourseReg.Modules.Catalog.Domain.Entities;

// Phạm vi áp dụng của học phần mở trong kỳ: Toàn trường, theo Khoa hoặc theo Ngành.
public enum CourseScopeType
{
    University = 1,
    Faculty = 2,
    Major = 3
}

// Thực thể xác định nhóm người học được phép đăng ký một học phần mở trong kỳ.
public sealed class CourseScope
{
    private CourseScope()
    {
    }

    private CourseScope(Guid id, Guid termCourseOfferingId, CourseScopeType scopeType, Guid? scopeId)
    {
        Id = id;
        TermCourseOfferingId = termCourseOfferingId;
        ScopeType = scopeType;
        ScopeId = scopeId;
    }

    public Guid Id { get; private set; }

    public Guid TermCourseOfferingId { get; private set; }

    public CourseScopeType ScopeType { get; private set; }

    public Guid? ScopeId { get; private set; }

    public TermCourseOffering? TermCourseOffering { get; private set; }

    public static CourseScope CreateUniversity(Guid termCourseOfferingId, Guid? id = null) =>
        Create(termCourseOfferingId, CourseScopeType.University, scopeId: null, id);

    public static CourseScope CreateFaculty(Guid termCourseOfferingId, Guid facultyId, Guid? id = null) =>
        Create(termCourseOfferingId, CourseScopeType.Faculty, DomainGuards.EnsureNonEmptyId(facultyId, nameof(facultyId)), id);

    public static CourseScope CreateMajor(Guid termCourseOfferingId, Guid majorId, Guid? id = null) =>
        Create(termCourseOfferingId, CourseScopeType.Major, DomainGuards.EnsureNonEmptyId(majorId, nameof(majorId)), id);

    public static CourseScope Create(
        Guid termCourseOfferingId,
        CourseScopeType scopeType,
        Guid? scopeId,
        Guid? id = null)
    {
        Guid courseScopeId = id.HasValue ? DomainGuards.EnsureNonEmptyId(id.Value, nameof(id)) : Guid.NewGuid();
        Guid validOfferingId = DomainGuards.EnsureNonEmptyId(termCourseOfferingId, nameof(termCourseOfferingId));

        if (!Enum.IsDefined(scopeType))
        {
            throw new CatalogDomainException(
                CatalogErrorCodes.InvalidScope,
                "Course scope type is invalid.");
        }

        if (scopeType == CourseScopeType.University && scopeId is not null)
        {
            throw new CatalogDomainException(
                CatalogErrorCodes.InvalidScope,
                "University scope must not specify a target scope ID.");
        }

        if (scopeType != CourseScopeType.University && (scopeId is null || scopeId == Guid.Empty))
        {
            throw new CatalogDomainException(
                CatalogErrorCodes.InvalidScope,
                "Faculty or major scope must specify a non-empty target scope ID.");
        }

        return new CourseScope(courseScopeId, validOfferingId, scopeType, scopeId);
    }
}
