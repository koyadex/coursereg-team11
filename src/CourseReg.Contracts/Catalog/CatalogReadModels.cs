namespace CourseReg.Contracts.Catalog;

// Mô hình đọc công khai cho lịch học một buổi (chỉ đọc, không lộ entity).
public sealed record ScheduleSlotDto(
    DayOfWeek Day,
    TimeOnly Start,
    TimeOnly End,
    string? RoomCode);

// Mô hình đọc công khai cho phạm vi áp dụng của học phần mở trong kỳ.
public sealed record CourseScopeDto(
    CatalogScopeKind ScopeType,
    Guid? ScopeId);

// Tiêu chí tìm kiếm/lọc danh sách lớp học phần (S-03).
public sealed record SectionListCriteria(
    Guid TermId,
    string? SearchTerm = null,
    Guid? FacultyId = null,
    Guid? MajorId = null,
    int Page = 1,
    int PageSize = 20);

// Dòng lớp học phần trong danh sách (chỉ mang dữ kiện L2; số chỗ còn do MOD-004 Registration tính).
public sealed record SectionListItemDto(
    Guid SectionId,
    Guid TermId,
    Guid TermCourseOfferingId,
    Guid CourseIdentityId,
    string CourseCode,
    string CourseName,
    string SectionCode,
    int Credits,
    string InstructorName,
    string RoomCode,
    int Capacity,
    IReadOnlyList<CourseScopeDto> Scopes,
    IReadOnlyList<ScheduleSlotDto> Schedules);

public sealed record SectionListDto(
    IReadOnlyList<SectionListItemDto> Items,
    int TotalCount,
    int Page,
    int PageSize);

// Chi tiết lớp học phần (S-04) kèm danh sách mã định danh môn tiên quyết.
public sealed record SectionDetailsDto(
    Guid SectionId,
    Guid TermId,
    Guid TermCourseOfferingId,
    Guid CourseIdentityId,
    string CourseCode,
    string CourseName,
    string SectionCode,
    int Credits,
    string InstructorName,
    string RoomCode,
    int Capacity,
    IReadOnlyList<CourseScopeDto> Scopes,
    IReadOnlyList<ScheduleSlotDto> Schedules,
    IReadOnlyList<Guid> PrerequisiteCourseIds);

// Dữ kiện điều kiện học vụ phục vụ MOD-004 Registration kiểm tra scope và tiên quyết (chỉ đọc).
public sealed record RegistrationFactsDto(
    Guid TermId,
    Guid CourseIdentityId,
    string CourseName,
    int Credits,
    bool IsCourseOfferedInTerm,
    bool IsScopeEligible,
    IReadOnlyList<CourseScopeDto> Scopes,
    IReadOnlyList<Guid> RequiredPrerequisiteCourseIds,
    IReadOnlyList<Guid> SatisfiedPrerequisiteCourseIds,
    IReadOnlyList<Guid> MissingPrerequisiteCourseIds,
    bool HasPassedAllPrerequisites);

// Thông tin phiên bản gói dữ liệu L2 sau khi activate hoặc truy vấn trạng thái batch.
public sealed record DatasetVersionDto(
    Guid BatchId,
    Guid TermId,
    string SourceVersion,
    string ChecksumSha256,
    CatalogBatchStatus Status,
    DateTimeOffset CreatedAtUtc,
    DateTimeOffset? ActivatedAtUtc);

// Kết quả staging/kiểm duyệt một gói L2 (idempotent khi trùng version + checksum).
public sealed record L2StageResultDto(
    Guid BatchId,
    CatalogBatchStatus Status,
    ValidationReport Report,
    bool IsDuplicateIdempotent);

// Dữ kiện đơn giá tín chỉ gốc theo năm học phục vụ MOD-005 Fees.
public sealed record FeeInputDto(
    Guid SchoolYearId,
    decimal AmountPerCreditVnd,
    string SourceVersion);

// Báo cáo mức độ sẵn sàng dữ liệu L2 của một học kỳ phục vụ MOD-003 Periods / màn hình A-01, A-02.
public sealed record TermReadinessDto(
    Guid TermId,
    bool IsReady,
    bool HasActiveBatch,
    bool HasOfferings,
    bool HasMissingScopes,
    bool HasFeeRate,
    IReadOnlyList<string> MissingGroups);
