namespace CourseReg.Contracts.Common;

// Cổng giao dịch dùng chung để phối hợp commit/rollback giữa các module mà không làm lộ DbContext.
public interface ITransactionScope
{
    Task ExecuteAsync(Func<CancellationToken, Task> operation, CancellationToken cancellationToken = default);

    Task<TResult> ExecuteAsync<TResult>(
        Func<CancellationToken, Task<TResult>> operation,
        CancellationToken cancellationToken = default);
}
