namespace CourseReg.Contracts.Common;

// Thông tin lỗi dùng chung với mã ổn định và khóa thông điệp để lớp Web ánh xạ sang nội dung tiếng Việt.
public sealed record ErrorInfo(string Code, string MessageKey, string? CorrelationId = null);

// Kết quả thao tác không mang dữ liệu trả về, tránh dùng exception để điều khiển luồng nghiệp vụ.
public sealed record OperationResult(bool IsSuccess, ErrorInfo? Error = null)
{
    public static OperationResult Success() => new(true);

    public static OperationResult Failure(string code, string messageKey, string? correlationId = null) =>
        new(false, new ErrorInfo(code, messageKey, correlationId));

    public static OperationResult<TValue> Success<TValue>(TValue value) => new(true, value);

    public static OperationResult<TValue> Failure<TValue>(string code, string messageKey, string? correlationId = null) =>
        new(false, default, new ErrorInfo(code, messageKey, correlationId));
}

// Kết quả thao tác có mang dữ liệu trả về cho các use case truy vấn hoặc cập nhật.
public sealed record OperationResult<TValue>(bool IsSuccess, TValue? Value = default, ErrorInfo? Error = null);
