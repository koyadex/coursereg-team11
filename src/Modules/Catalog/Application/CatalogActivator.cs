using CourseReg.Contracts.Catalog;
using CourseReg.Contracts.Common;
using CourseReg.Modules.Catalog.Application.Abstractions;
using CourseReg.Modules.Catalog.Domain.Entities;

namespace CourseReg.Modules.Catalog.Application;

// Điều phối quy trình staging -> validate -> activate nguyên gói L2 theo ADR-06; idempotent và chặn sửa kỳ đang chạy.
public sealed class CatalogActivator : ICatalogImportService
{
    private readonly IStagingRepository _stagingRepository;
    private readonly BundleValidator _bundleValidator;
    private readonly ITermFreezeChecker _termFreezeChecker;
    private readonly IClock _clock;

    public CatalogActivator(
        IStagingRepository stagingRepository,
        BundleValidator bundleValidator,
        ITermFreezeChecker termFreezeChecker,
        IClock clock)
    {
        ArgumentNullException.ThrowIfNull(stagingRepository);
        ArgumentNullException.ThrowIfNull(bundleValidator);
        ArgumentNullException.ThrowIfNull(termFreezeChecker);
        ArgumentNullException.ThrowIfNull(clock);

        _stagingRepository = stagingRepository;
        _bundleValidator = bundleValidator;
        _termFreezeChecker = termFreezeChecker;
        _clock = clock;
    }

    public async Task<OperationResult<L2StageResultDto>> StageAndValidateAsync(
        L2BundleDto bundle,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(bundle);

        string normalizedVersion = bundle.SourceVersion?.Trim() ?? string.Empty;
        string normalizedChecksum = bundle.ChecksumSha256?.Trim().ToLowerInvariant() ?? string.Empty;

        // Idempotency theo (TermId, SourceVersion): cùng checksum trả về kết quả cũ, khác checksum báo xung đột phiên bản.
        if (bundle.TermId != Guid.Empty && !string.IsNullOrWhiteSpace(normalizedVersion))
        {
            L2ImportBatch? existing = await _stagingRepository
                .GetBatchByTermAndVersionAsync(bundle.TermId, normalizedVersion, cancellationToken)
                .ConfigureAwait(false);

            if (existing is not null)
            {
                if (!string.Equals(existing.ChecksumSha256, normalizedChecksum, StringComparison.OrdinalIgnoreCase))
                {
                    return OperationResult.Failure<L2StageResultDto>(
                        CatalogContractErrorCodes.VersionConflict,
                        CatalogMessageKeys.VersionConflict);
                }

                ValidationReport existingReport = existing.Status == ImportBatchStatus.Rejected
                    ? ValidationReport.CreateInvalid(
                        existing.TermId,
                        existing.SourceVersion,
                        existing.ChecksumSha256,
                        [
                            new ValidationIssue(
                                existing.TermId,
                                "Manifest",
                                0,
                                existing.SourceVersion,
                                CatalogContractErrorCodes.BundleInvalid,
                                existing.ValidationSummary ?? "Batch was previously rejected.")
                        ])
                    : ValidationReport.CreateValid(existing.TermId, existing.SourceVersion, existing.ChecksumSha256);

                return OperationResult.Success(new L2StageResultDto(
                    existing.Id,
                    MapStatus(existing.Status),
                    existingReport,
                    IsDuplicateIdempotent: true));
            }
        }

        IReadOnlyDictionary<string, Guid> existingFaculties = await _stagingRepository.GetExistingFacultyIdsByCodeAsync(cancellationToken).ConfigureAwait(false);
        IReadOnlyDictionary<string, Guid> existingMajors = await _stagingRepository.GetExistingMajorIdsByCodeAsync(cancellationToken).ConfigureAwait(false);
        IReadOnlyDictionary<string, Guid> existingCourses = await _stagingRepository.GetExistingCourseIdsByCodeAsync(cancellationToken).ConfigureAwait(false);
        IReadOnlyList<(Guid, Guid)> existingEdges = await _stagingRepository.GetExistingPrerequisiteEdgesAsync(cancellationToken).ConfigureAwait(false);

        ValidationReport report = _bundleValidator.Validate(bundle, existingFaculties, existingMajors, existingCourses, existingEdges);

        // Nếu manifest không hợp lệ đến mức không tạo được L2ImportBatch thì trả lỗi trực tiếp (không tạo dòng rác).
        if (bundle.TermId == Guid.Empty ||
            string.IsNullOrWhiteSpace(normalizedVersion) ||
            normalizedVersion.Length > L2ImportBatch.SourceVersionMaxLength ||
            normalizedChecksum.Length != L2ImportBatch.ChecksumMaxLength ||
            !normalizedChecksum.All(char.IsAsciiHexDigit))
        {
            return OperationResult.Failure<L2StageResultDto>(
                CatalogContractErrorCodes.BundleInvalid,
                CatalogMessageKeys.BundleInvalid);
        }

        DateTimeOffset nowUtc = _clock.UtcNow;
        L2ImportBatch batch = L2ImportBatch.Create(
            bundle.TermId,
            normalizedVersion,
            normalizedChecksum,
            nowUtc,
            report.ToSummary(L2ImportBatch.ValidationSummaryMaxLength));

        if (!report.IsValid)
        {
            batch.MarkRejected(nowUtc, report.ToSummary(L2ImportBatch.ValidationSummaryMaxLength));
            await _stagingRepository.SaveStagedBatchAsync(batch, bundle: null, cancellationToken).ConfigureAwait(false);

            return OperationResult.Success(new L2StageResultDto(
                batch.Id,
                CatalogBatchStatus.Rejected,
                report,
                IsDuplicateIdempotent: false));
        }

        await _stagingRepository.SaveStagedBatchAsync(batch, bundle, cancellationToken).ConfigureAwait(false);

        return OperationResult.Success(new L2StageResultDto(
            batch.Id,
            CatalogBatchStatus.Staged,
            report,
            IsDuplicateIdempotent: false));
    }

    public async Task<OperationResult<DatasetVersionDto>> ActivateAsync(
        Guid batchId,
        CancellationToken cancellationToken = default)
    {
        if (batchId == Guid.Empty)
        {
            return OperationResult.Failure<DatasetVersionDto>(
                CatalogContractErrorCodes.BatchNotFound,
                CatalogMessageKeys.BatchNotFound);
        }

        L2ImportBatch? batch = await _stagingRepository.GetBatchByIdAsync(batchId, cancellationToken).ConfigureAwait(false);
        if (batch is null)
        {
            return OperationResult.Failure<DatasetVersionDto>(
                CatalogContractErrorCodes.BatchNotFound,
                CatalogMessageKeys.BatchNotFound);
        }

        if (batch.Status == ImportBatchStatus.Active)
        {
            // Activate lặp lại cùng batch đã Active trả về kết quả idempotent.
            return OperationResult.Success(ToDatasetVersion(batch));
        }

        if (batch.Status == ImportBatchStatus.Rejected)
        {
            return OperationResult.Failure<DatasetVersionDto>(
                CatalogContractErrorCodes.BatchRejected,
                CatalogMessageKeys.BatchRejected);
        }

        // Chặn ghi đè dữ liệu của học kỳ đang chạy (ADR-06 / AC-DATA-13).
        bool isFrozen = await _termFreezeChecker.IsTermFrozenAsync(batch.TermId, cancellationToken).ConfigureAwait(false);
        if (isFrozen)
        {
            return OperationResult.Failure<DatasetVersionDto>(
                CatalogContractErrorCodes.DatasetFrozen,
                CatalogMessageKeys.DatasetFrozen);
        }

        L2BundleDto? stagedBundle = await _stagingRepository.GetStagedBundleAsync(batch.Id, cancellationToken).ConfigureAwait(false);
        if (stagedBundle is null)
        {
            return OperationResult.Failure<DatasetVersionDto>(
                CatalogContractErrorCodes.BundleInvalid,
                CatalogMessageKeys.BundleInvalid);
        }

        // Kiểm tra lại trước khi activate để chặn TOCTOU nếu dữ liệu nền đã đổi sau bước staging.
        IReadOnlyDictionary<string, Guid> existingFaculties = await _stagingRepository.GetExistingFacultyIdsByCodeAsync(cancellationToken).ConfigureAwait(false);
        IReadOnlyDictionary<string, Guid> existingMajors = await _stagingRepository.GetExistingMajorIdsByCodeAsync(cancellationToken).ConfigureAwait(false);
        IReadOnlyDictionary<string, Guid> existingCourses = await _stagingRepository.GetExistingCourseIdsByCodeAsync(cancellationToken).ConfigureAwait(false);
        IReadOnlyList<(Guid, Guid)> existingEdges = await _stagingRepository.GetExistingPrerequisiteEdgesAsync(cancellationToken).ConfigureAwait(false);

        ValidationReport recheck = _bundleValidator.Validate(stagedBundle, existingFaculties, existingMajors, existingCourses, existingEdges);
        if (!recheck.IsValid)
        {
            return OperationResult.Failure<DatasetVersionDto>(
                CatalogContractErrorCodes.BundleInvalid,
                CatalogMessageKeys.BundleInvalid);
        }

        DateTimeOffset activatedAtUtc = _clock.UtcNow;
        await _stagingRepository
            .ActivateBatchAtomicallyAsync(batch, stagedBundle, activatedAtUtc, cancellationToken)
            .ConfigureAwait(false);

        return OperationResult.Success(ToDatasetVersion(batch));
    }

    private static DatasetVersionDto ToDatasetVersion(L2ImportBatch batch) =>
        new(
            batch.Id,
            batch.TermId,
            batch.SourceVersion,
            batch.ChecksumSha256,
            MapStatus(batch.Status),
            batch.CreatedAtUtc,
            batch.ActivatedAtUtc);

    private static CatalogBatchStatus MapStatus(ImportBatchStatus status) =>
        status switch
        {
            ImportBatchStatus.Staged => CatalogBatchStatus.Staged,
            ImportBatchStatus.Active => CatalogBatchStatus.Active,
            ImportBatchStatus.Rejected => CatalogBatchStatus.Rejected,
            _ => throw new ArgumentOutOfRangeException(nameof(status), status, "Unsupported import batch status.")
        };
}
