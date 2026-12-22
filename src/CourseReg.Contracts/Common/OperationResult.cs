namespace CourseReg.Contracts.Common;

// Thông tin lỗi dùng chung với mã ổn định và khóa thông điệp để lớp Web/API ánh xạ sang tiếng Việt hoặc ProblemDetails.
public sealed record ErrorInfo
{
    private ErrorInfo(string code, string messageKey, string? correlationId)
    {
        Code = code;
        MessageKey = messageKey;
        CorrelationId = correlationId;
    }

    public string Code { get; }

    public string MessageKey { get; }

    public string? CorrelationId { get; }

    public static ErrorInfo Create(string code, string messageKey, string? correlationId = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(code);
        ArgumentException.ThrowIfNullOrWhiteSpace(messageKey);

        string? normalizedCorrelationId = string.IsNullOrWhiteSpace(correlationId)
            ? null
            : correlationId.Trim();

        return new ErrorInfo(code.Trim(), messageKey.Trim(), normalizedCorrelationId);
    }
}

// Kết quả thao tác không mang dữ liệu trả về; khóa constructor để bảo vệ bất biến thành công/thất bại.
public sealed record OperationResult
{
    private OperationResult(bool isSuccess, ErrorInfo? error)
    {
        IsSuccess = isSuccess;
        Error = error;
    }

    public bool IsSuccess { get; }

    public ErrorInfo? Error { get; }

    public static OperationResult Success() => new(true, null);

    public static OperationResult Failure(ErrorInfo error)
    {
        ArgumentNullException.ThrowIfNull(error);
        return new OperationResult(false, error);
    }

    public static OperationResult Failure(string code, string messageKey, string? correlationId = null) =>
        Failure(ErrorInfo.Create(code, messageKey, correlationId));

    public static OperationResult<TValue> Success<TValue>(TValue value) =>
        OperationResult<TValue>.CreateSuccess(value);

    public static OperationResult<TValue> Failure<TValue>(ErrorInfo error) =>
        OperationResult<TValue>.CreateFailure(error);

    public static OperationResult<TValue> Failure<TValue>(string code, string messageKey, string? correlationId = null) =>
        OperationResult<TValue>.CreateFailure(ErrorInfo.Create(code, messageKey, correlationId));
}

// Kết quả thao tác có mang dữ liệu trả về cho các use case truy vấn hoặc cập nhật; luôn tạo qua factory method.
public sealed record OperationResult<TValue>
{
    private OperationResult(bool isSuccess, TValue? value, ErrorInfo? error)
    {
        IsSuccess = isSuccess;
        Value = value;
        Error = error;
    }

    public bool IsSuccess { get; }

    public TValue? Value { get; }

    public ErrorInfo? Error { get; }

    internal static OperationResult<TValue> CreateSuccess(TValue value) => new(true, value, null);

    internal static OperationResult<TValue> CreateFailure(ErrorInfo error)
    {
        ArgumentNullException.ThrowIfNull(error);
        return new OperationResult<TValue>(false, default, error);
    }
}
