namespace CourseReg.Contracts.Common;

// Cổng giao dịch dùng chung để phối hợp commit/rollback giữa các module mà không làm lộ DbContext.
// Ném TransactionOutcomeUnknownException khi không xác định được commit đã thành công hay chưa; mọi exception khác nghĩa là đã rollback.
public interface ITransactionScope
{
    Task ExecuteAsync(Func<CancellationToken, Task> operation, CancellationToken cancellationToken = default);

    Task<TResult> ExecuteAsync<TResult>(
        Func<CancellationToken, Task<TResult>> operation,
        CancellationToken cancellationToken = default);
}
