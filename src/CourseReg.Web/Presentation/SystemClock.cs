using CourseReg.Contracts.Common;

namespace CourseReg.Web.Presentation;

// Triển khai mặc định IClock dựa trên đồng hồ UTC của máy chủ.
public sealed class SystemClock : IClock
{
    public DateTimeOffset UtcNow => DateTimeOffset.UtcNow;
}
