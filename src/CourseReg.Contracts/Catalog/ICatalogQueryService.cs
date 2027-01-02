using CourseReg.Contracts.Common;

namespace CourseReg.Contracts.Catalog;

// Cổng truy vấn read-only của MOD-002 Catalog phục vụ Registration, Fees, Periods và tầng Web/API.
public interface ICatalogQueryService
{
    Task<OperationResult<SectionListDto>> ListSectionsAsync(
        SectionListCriteria criteria,
        Guid? studentFacultyId = null,
        Guid? studentMajorId = null,
        CancellationToken cancellationToken = default);

    Task<OperationResult<SectionDetailsDto>> GetSectionAsync(
        Guid sectionId,
        CancellationToken cancellationToken = default);

    Task<OperationResult<RegistrationFactsDto>> GetRegistrationFactsAsync(
        Guid studentId,
        Guid termId,
        Guid courseId,
        Guid? studentFacultyId,
        Guid? studentMajorId,
        CancellationToken cancellationToken = default);

    Task<OperationResult<FeeInputDto>> GetFeeInputAsync(
        Guid schoolYearId,
        CancellationToken cancellationToken = default);

    Task<OperationResult<TermReadinessDto>> GetTermReadinessAsync(
        Guid termId,
        Guid schoolYearId,
        CancellationToken cancellationToken = default);
}
