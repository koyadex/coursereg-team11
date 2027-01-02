using CourseReg.Contracts.Catalog;
using CourseReg.Modules.Catalog.Domain.Entities;

namespace CourseReg.Modules.Catalog.Application.Abstractions;

// Cổng lưu trữ staging và kích hoạt nguyên gói (atomic) cho dữ liệu L2 theo ADR-06.
public interface IStagingRepository
{
    Task<L2ImportBatch?> GetBatchByIdAsync(Guid batchId, CancellationToken cancellationToken = default);

    Task<L2ImportBatch?> GetBatchByTermAndVersionAsync(
        Guid termId,
        string sourceVersion,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<(Guid CourseIdentityId, Guid PrerequisiteCourseId)>> GetExistingPrerequisiteEdgesAsync(
        CancellationToken cancellationToken = default);

    Task<IReadOnlyDictionary<string, Guid>> GetExistingCourseIdsByCodeAsync(
        CancellationToken cancellationToken = default);

    Task<IReadOnlyDictionary<string, Guid>> GetExistingFacultyIdsByCodeAsync(
        CancellationToken cancellationToken = default);

    Task<IReadOnlyDictionary<string, Guid>> GetExistingMajorIdsByCodeAsync(
        CancellationToken cancellationToken = default);

    // Lưu bản ghi batch và payload staging (JSON trung lập trong bộ nhớ hoặc kho staging) mà chưa xuất bản ra bảng vận hành.
    Task SaveStagedBatchAsync(
        L2ImportBatch batch,
        L2BundleDto? bundle,
        CancellationToken cancellationToken = default);

    // Lấy lại bundle đã staging để kích hoạt nguyên gói khi gọi ActivateAsync(batchId).
    Task<L2BundleDto?> GetStagedBundleAsync(Guid batchId, CancellationToken cancellationToken = default);

    // Áp dụng toàn bộ gói L2 sạch và đánh dấu batch Active trong cùng một transaction DB; lỗi phải rollback toàn bộ.
    Task ActivateBatchAtomicallyAsync(
        L2ImportBatch batch,
        L2BundleDto bundle,
        DateTimeOffset activatedAtUtc,
        CancellationToken cancellationToken = default);
}
