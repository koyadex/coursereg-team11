using CourseReg.Contracts.Common;

namespace CourseReg.Contracts.Catalog;

// Cổng adapter chuyển đổi gói dữ liệu L2 vật lý (CSV/JSON) sang DTO trung lập theo ADR-06.
public interface IL2BundleSource
{
    Task<OperationResult<L2BundleDto>> ReadAsync(
        Stream content,
        L2BundleFormat format,
        CancellationToken cancellationToken = default);
}
