using CourseReg.Modules.Catalog.Application.Abstractions;

namespace CourseReg.Modules.Catalog.Infrastructure.Persistence.Repositories;

// Chính sách mặc định an toàn theo ADR-06: kỳ đã có gói L2 Active được coi là đang đóng băng (không ghi đè giữa kỳ).
// Composition root có thể thay thế bằng adapter đọc trạng thái thực tế từ MOD-003 Periods khi sẵn sàng.
internal sealed class ActiveBatchTermFreezeChecker : ITermFreezeChecker
{
    private readonly ICatalogReadRepository _readRepository;

    public ActiveBatchTermFreezeChecker(ICatalogReadRepository readRepository)
    {
        ArgumentNullException.ThrowIfNull(readRepository);
        _readRepository = readRepository;
    }

    public Task<bool> IsTermFrozenAsync(Guid termId, CancellationToken cancellationToken = default) =>
        _readRepository.HasActiveBatchForTermAsync(termId, cancellationToken);
}
