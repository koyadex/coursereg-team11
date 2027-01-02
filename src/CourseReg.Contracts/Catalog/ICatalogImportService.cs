using CourseReg.Contracts.Common;

namespace CourseReg.Contracts.Catalog;

// Cổng staging/validate/activate gói dữ liệu L2 theo nguyên tắc atomic và đóng băng kỳ đang chạy (ADR-06).
public interface ICatalogImportService
{
    Task<OperationResult<L2StageResultDto>> StageAndValidateAsync(
        L2BundleDto bundle,
        CancellationToken cancellationToken = default);

    Task<OperationResult<DatasetVersionDto>> ActivateAsync(
        Guid batchId,
        CancellationToken cancellationToken = default);
}
