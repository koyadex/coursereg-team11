namespace CourseReg.Contracts.Common;

// Cổng cung cấp thời gian UTC hiện tại để các module không phụ thuộc trực tiếp vào đồng hồ hệ thống.
public interface IClock
{
    DateTimeOffset UtcNow { get; }
}
