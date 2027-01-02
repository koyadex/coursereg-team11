using CourseReg.Contracts.Catalog;

namespace CourseReg.Modules.Catalog.Application.Abstractions;

// Dữ kiện học phần mở trong kỳ đọc từ Catalog storage (nội bộ Application, không lộ entity).
public sealed record OfferingFactsModel(
    Guid TermCourseOfferingId,
    Guid TermId,
    Guid CourseIdentityId,
    string CourseName,
    int Credits,
    IReadOnlyList<CourseScopeDto> Scopes);

// Cổng truy vấn read-only cho tầng Application của Catalog; triển khai phải dùng AsNoTracking và tránh N+1.
public interface ICatalogReadRepository
{
    Task<SectionListDto> ListSectionsAsync(
        SectionListCriteria criteria,
        Guid? studentFacultyId,
        Guid? studentMajorId,
        CancellationToken cancellationToken = default);

    Task<SectionDetailsDto?> GetSectionDetailsAsync(
        Guid sectionId,
        CancellationToken cancellationToken = default);

    Task<OfferingFactsModel?> GetOfferingFactsAsync(
        Guid termId,
        Guid courseIdentityId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Guid>> GetPrerequisiteCourseIdsAsync(
        Guid courseIdentityId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Guid>> GetPassedCourseIdsBeforeTermAsync(
        Guid studentId,
        Guid currentTermId,
        IReadOnlyCollection<Guid> requiredCourseIds,
        CancellationToken cancellationToken = default);

    Task<FeeInputDto?> GetLatestFeeRateAsync(
        Guid schoolYearId,
        CancellationToken cancellationToken = default);

    Task<bool> HasActiveBatchForTermAsync(
        Guid termId,
        CancellationToken cancellationToken = default);

    Task<bool> HasOfferingsForTermAsync(
        Guid termId,
        CancellationToken cancellationToken = default);

    Task<bool> HasOfferingsMissingScopesAsync(
        Guid termId,
        CancellationToken cancellationToken = default);
}
