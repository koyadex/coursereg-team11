namespace CourseReg.Contracts.Common;

// Quy ước múi giờ nghiệp vụ và cửa sổ nửa mở [start, end) theo thiết kế hệ thống.
public static class BusinessTime
{
    public const string TimeZoneId = "Asia/Ho_Chi_Minh";

    private static readonly Lazy<TimeZoneInfo> CachedTimeZone = new(
        () => TimeZoneInfo.FindSystemTimeZoneById(TimeZoneId));

    public static TimeZoneInfo TimeZone => CachedTimeZone.Value;

    public static DateTimeOffset ToBusinessTime(DateTimeOffset timestamp) =>
        TimeZoneInfo.ConvertTime(timestamp, TimeZone);

    // Kiểm tra thời điểm nằm trong khoảng nửa mở [start, end): tại start hợp lệ, tại end đã đóng.
    public static bool IsWithinHalfOpenWindow(DateTimeOffset instant, DateTimeOffset start, DateTimeOffset end)
    {
        if (end <= start)
        {
            throw new ArgumentException("End time must be greater than start time.", nameof(end));
        }

        return instant >= start && instant < end;
    }
}
