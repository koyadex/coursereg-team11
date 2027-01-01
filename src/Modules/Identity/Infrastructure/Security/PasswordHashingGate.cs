using CourseReg.Modules.Identity.Application;
using Microsoft.Extensions.Options;

namespace CourseReg.Modules.Identity.Infrastructure.Security;

// Giới hạn số phép băm Argon2id chạy đồng thời toàn tiến trình để nhiều lượt đăng nhập cùng lúc không làm cạn bộ nhớ (ADR-16).
internal sealed class PasswordHashingGate : IDisposable
{
    private readonly SemaphoreSlim _slots;
    private readonly int _maxPending;
    private int _pending;

    public PasswordHashingGate(IOptions<Argon2idOptions> options)
    {
        ArgumentNullException.ThrowIfNull(options);
        _slots = new SemaphoreSlim(options.Value.MaxConcurrentHashes, options.Value.MaxConcurrentHashes);
        _maxPending = options.Value.MaxConcurrentHashes + options.Value.MaxQueuedHashes;
    }

    // Trả về false khi hàng đợi đã đầy; khi trả về true, caller bắt buộc gọi Release.
    public async Task<bool> TryEnterAsync(CancellationToken cancellationToken)
    {
        if (Interlocked.Increment(ref _pending) > _maxPending)
        {
            Interlocked.Decrement(ref _pending);
            return false;
        }

        try
        {
            await _slots.WaitAsync(cancellationToken);
            return true;
        }
        catch
        {
            Interlocked.Decrement(ref _pending);
            throw;
        }
    }

    public void Release()
    {
        _slots.Release();
        Interlocked.Decrement(ref _pending);
    }

    public void Dispose() => _slots.Dispose();
}
