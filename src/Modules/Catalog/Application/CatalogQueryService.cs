using CourseReg.Contracts.Catalog;
using CourseReg.Contracts.Common;
using CourseReg.Modules.Catalog.Application.Abstractions;

namespace CourseReg.Modules.Catalog.Application;

// Dịch vụ truy vấn read-only của MOD-002 Catalog; không sửa dữ liệu L2 và không truy cập bảng Enrollment.
public sealed class CatalogQueryService : ICatalogQueryService
{
    public const int MaxPageSize = 100;

    private readonly ICatalogReadRepository _readRepository;
    private readonly ICourseScopeResolver _scopeResolver;

    public CatalogQueryService(
        ICatalogReadRepository readRepository,
        ICourseScopeResolver scopeResolver)
    {
        ArgumentNullException.ThrowIfNull(readRepository);
        ArgumentNullException.ThrowIfNull(scopeResolver);

        _readRepository = readRepository;
        _scopeResolver = scopeResolver;
    }

    public async Task<OperationResult<SectionListDto>> ListSectionsAsync(
        SectionListCriteria criteria,
        Guid? studentFacultyId = null,
        Guid? studentMajorId = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(criteria);

        if (criteria.TermId == Guid.Empty || criteria.Page < 1 || criteria.PageSize < 1 || criteria.PageSize > MaxPageSize)
        {
            return OperationResult.Failure<SectionListDto>(
                CatalogContractErrorCodes.InvalidCriteria,
                CatalogMessageKeys.InvalidCriteria);
        }

        SectionListDto result = await _readRepository
            .ListSectionsAsync(criteria, studentFacultyId, studentMajorId, cancellationToken)
            .ConfigureAwait(false);

        return OperationResult.Success(result);
    }

    public async Task<OperationResult<SectionDetailsDto>> GetSectionAsync(
        Guid sectionId,
        CancellationToken cancellationToken = default)
    {
        if (sectionId == Guid.Empty)
        {
            return OperationResult.Failure<SectionDetailsDto>(
                CatalogContractErrorCodes.InvalidCriteria,
                CatalogMessageKeys.InvalidCriteria);
        }

        SectionDetailsDto? details = await _readRepository
            .GetSectionDetailsAsync(sectionId, cancellationToken)
            .ConfigureAwait(false);

        return details is null
            ? OperationResult.Failure<SectionDetailsDto>(CatalogContractErrorCodes.NotFound, CatalogMessageKeys.NotFound)
            : OperationResult.Success(details);
    }

    public async Task<OperationResult<RegistrationFactsDto>> GetRegistrationFactsAsync(
        Guid studentId,
        Guid termId,
        Guid courseId,
        Guid? studentFacultyId,
        Guid? studentMajorId,
        CancellationToken cancellationToken = default)
    {
        if (studentId == Guid.Empty || termId == Guid.Empty || courseId == Guid.Empty)
        {
            return OperationResult.Failure<RegistrationFactsDto>(
                CatalogContractErrorCodes.InvalidCriteria,
                CatalogMessageKeys.InvalidCriteria);
        }

        OfferingFactsModel? offering = await _readRepository
            .GetOfferingFactsAsync(termId, courseId, cancellationToken)
            .ConfigureAwait(false);

        if (offering is null)
        {
            return OperationResult.Success(new RegistrationFactsDto(
                termId,
                courseId,
                CourseName: string.Empty,
                Credits: 0,
                IsCourseOfferedInTerm: false,
                IsScopeEligible: false,
                Scopes: [],
                RequiredPrerequisiteCourseIds: [],
                SatisfiedPrerequisiteCourseIds: [],
                MissingPrerequisiteCourseIds: [],
                HasPassedAllPrerequisites: false));
        }

        bool isScopeEligible = _scopeResolver.IsEligible(offering.Scopes, studentFacultyId, studentMajorId);

        IReadOnlyList<Guid> requiredPrereqs = await _readRepository
            .GetPrerequisiteCourseIdsAsync(courseId, cancellationToken)
            .ConfigureAwait(false);

        // Chỉ kết quả Đạt ở các học kỳ trước/khác mới thỏa tiên quyết (REQ-PREREQ-01 / TEST-08).
        IReadOnlyList<Guid> satisfiedPrereqs = requiredPrereqs.Count == 0
            ? []
            : await _readRepository
                .GetPassedCourseIdsBeforeTermAsync(studentId, termId, requiredPrereqs, cancellationToken)
                .ConfigureAwait(false);

        HashSet<Guid> satisfiedSet = [.. satisfiedPrereqs];
        Guid[] missingPrereqs = requiredPrereqs
            .Where(prereqId => !satisfiedSet.Contains(prereqId))
            .ToArray();

        return OperationResult.Success(new RegistrationFactsDto(
            termId,
            courseId,
            offering.CourseName,
            offering.Credits,
            IsCourseOfferedInTerm: true,
            isScopeEligible,
            offering.Scopes,
            requiredPrereqs,
            satisfiedPrereqs,
            missingPrereqs,
            HasPassedAllPrerequisites: missingPrereqs.Length == 0));
    }

    public async Task<OperationResult<FeeInputDto>> GetFeeInputAsync(
        Guid schoolYearId,
        CancellationToken cancellationToken = default)
    {
        if (schoolYearId == Guid.Empty)
        {
            return OperationResult.Failure<FeeInputDto>(
                CatalogContractErrorCodes.InvalidCriteria,
                CatalogMessageKeys.InvalidCriteria);
        }

        FeeInputDto? feeInput = await _readRepository
            .GetLatestFeeRateAsync(schoolYearId, cancellationToken)
            .ConfigureAwait(false);

        return feeInput is null
            ? OperationResult.Failure<FeeInputDto>(CatalogContractErrorCodes.NotFound, CatalogMessageKeys.NotFound)
            : OperationResult.Success(feeInput);
    }

    public async Task<OperationResult<TermReadinessDto>> GetTermReadinessAsync(
        Guid termId,
        Guid schoolYearId,
        CancellationToken cancellationToken = default)
    {
        if (termId == Guid.Empty || schoolYearId == Guid.Empty)
        {
            return OperationResult.Failure<TermReadinessDto>(
                CatalogContractErrorCodes.InvalidCriteria,
                CatalogMessageKeys.InvalidCriteria);
        }

        bool hasActiveBatch = await _readRepository.HasActiveBatchForTermAsync(termId, cancellationToken).ConfigureAwait(false);
        bool hasOfferings = await _readRepository.HasOfferingsForTermAsync(termId, cancellationToken).ConfigureAwait(false);
        bool hasMissingScopes = hasOfferings && await _readRepository.HasOfferingsMissingScopesAsync(termId, cancellationToken).ConfigureAwait(false);
        bool hasFeeRate = await _readRepository.GetLatestFeeRateAsync(schoolYearId, cancellationToken).ConfigureAwait(false) is not null;

        List<string> missingGroups = [];
        if (!hasActiveBatch)
        {
            missingGroups.Add("ActiveBatch");
        }

        if (!hasOfferings)
        {
            missingGroups.Add("Offerings");
        }

        if (hasMissingScopes)
        {
            missingGroups.Add("CourseScopes");
        }

        if (!hasFeeRate)
        {
            missingGroups.Add("FeeRate");
        }

        return OperationResult.Success(new TermReadinessDto(
            termId,
            IsReady: missingGroups.Count == 0,
            hasActiveBatch,
            hasOfferings,
            hasMissingScopes,
            hasFeeRate,
            missingGroups));
    }
}
