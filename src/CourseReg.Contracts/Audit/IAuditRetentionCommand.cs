namespace CourseReg.Contracts.Audit;

// Cổng bảo trì xóa có kiểm soát các bản ghi audit Admin đã quá hạn lưu giữ (90 ngày); không ảnh hưởng snapshot lịch sử học vụ.
public interface IAuditRetentionCommand
{
    Task<int> PurgeExpiredAsync(
        DateTimeOffset beforeUtc,
        CancellationToken cancellationToken = default);
}
