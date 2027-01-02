namespace CourseReg.Modules.Catalog.Application.Abstractions;

// Cổng kiểm tra học kỳ có đang chạy/bị đóng băng dataset L2 hay không (ADR-06 / AC-DATA-13).
public interface ITermFreezeChecker
{
    Task<bool> IsTermFrozenAsync(Guid termId, CancellationToken cancellationToken = default);
}
