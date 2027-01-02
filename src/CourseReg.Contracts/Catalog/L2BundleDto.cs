namespace CourseReg.Contracts.Catalog;

// DTO trung lập đại diện cho một gói dữ liệu L2 sau khi tách khỏi định dạng vật lý CSV/JSON.
public sealed record L2BundleDto(
    Guid SchoolYearId,
    Guid TermId,
    string SourceVersion,
    string ChecksumSha256,
    IReadOnlyList<L2FacultyRow> Faculties,
    IReadOnlyList<L2MajorRow> Majors,
    IReadOnlyList<L2CohortRow> Cohorts,
    IReadOnlyList<L2CourseRow> Courses,
    IReadOnlyList<L2PrerequisiteRow> Prerequisites,
    IReadOnlyList<L2OfferingRow> Offerings,
    IReadOnlyList<L2ScopeRow> Scopes,
    IReadOnlyList<L2SectionRow> Sections,
    IReadOnlyList<L2ScheduleRow> Schedules,
    IReadOnlyList<L2PassedCourseRow> PassedCourses,
    IReadOnlyList<L2FeeRateRow> FeeRates);

public sealed record L2FacultyRow(
    int LineNumber,
    string Code,
    string Name,
    Guid? Id = null);

public sealed record L2MajorRow(
    int LineNumber,
    string FacultyCode,
    string Code,
    string Name,
    Guid? Id = null);

public sealed record L2CohortRow(
    int LineNumber,
    string Code,
    string Name,
    int EntryYear,
    Guid? Id = null);

public sealed record L2CourseRow(
    int LineNumber,
    string Code,
    string DefaultName,
    int DefaultCredits,
    string ManagingFacultyCode,
    Guid? Id = null);

public sealed record L2PrerequisiteRow(
    int LineNumber,
    string CourseCode,
    string PrerequisiteCourseCode);

public sealed record L2OfferingRow(
    int LineNumber,
    string CourseCode,
    string CourseName,
    int Credits,
    Guid? Id = null);

public sealed record L2ScopeRow(
    int LineNumber,
    string CourseCode,
    CatalogScopeKind ScopeType,
    string? TargetCode);

public sealed record L2SectionRow(
    int LineNumber,
    string CourseCode,
    string SectionCode,
    string InstructorName,
    string RoomCode,
    int Capacity,
    Guid? Id = null);

public sealed record L2ScheduleRow(
    int LineNumber,
    string CourseCode,
    string SectionCode,
    DayOfWeek DayOfWeek,
    TimeOnly StartTime,
    TimeOnly EndTime,
    string? RoomCode = null);

public sealed record L2PassedCourseRow(
    int LineNumber,
    Guid StudentId,
    string CourseCode,
    Guid TermId);

public sealed record L2FeeRateRow(
    int LineNumber,
    Guid SchoolYearId,
    decimal AmountPerCreditVnd,
    string SourceVersion,
    Guid? Id = null);
