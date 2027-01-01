using System.Data.Common;
using CourseReg.Contracts.Common;
using Npgsql;

namespace CourseReg.Web.Persistence;

// Quản lý một giao dịch PostgreSQL dùng chung trên scope hiện tại để các module phối hợp commit/rollback mà không lộ DbContext.
public sealed class NpgsqlTransactionScope : ITransactionScope, IDbTransactionAccessor
{
    private readonly string _connectionString;
    private NpgsqlTransaction? _current;

    public NpgsqlTransactionScope(string connectionString)
    {
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException(
                "Connection string 'ConnectionStrings:Default' must be configured for NpgsqlTransactionScope.");
        }

        _connectionString = connectionString;
    }

    public DbTransaction? Current => _current;

    public Task ExecuteAsync(
        Func<CancellationToken, Task> operation,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(operation);

        return ExecuteAsync<object?>(
            async ct =>
            {
                await operation(ct);
                return null;
            },
            cancellationToken);
    }

    public async Task<TResult> ExecuteAsync<TResult>(
        Func<CancellationToken, Task<TResult>> operation,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(operation);

        // Chặn lồng transaction vô tình để giữ ranh giới commit/rollback rõ ràng trong một scope.
        if (_current is not null)
        {
            throw new InvalidOperationException("Nested transaction scopes are not supported.");
        }

        await using NpgsqlConnection connection = new(_connectionString);
        await connection.OpenAsync(cancellationToken);
        await using NpgsqlTransaction transaction = await connection.BeginTransactionAsync(cancellationToken);

        _current = transaction;
        try
        {
            TResult result = await operation(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return result;
        }
        finally
        {
            // Luôn xóa Current trước khi thoát; nếu chưa commit thì DisposeAsync tự rollback mà không che lấp lỗi gốc.
            _current = null;
        }
    }
}
