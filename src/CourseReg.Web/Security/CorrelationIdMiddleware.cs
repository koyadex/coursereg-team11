using System.Text.RegularExpressions;

namespace CourseReg.Web.Security;

// Gắn mã tương quan an toàn cho mỗi request để tra cứu log lỗi mà không ghi PII hay dữ liệu nhạy cảm.
public sealed partial class CorrelationIdMiddleware
{
    public const string HeaderName = "X-Correlation-Id";
    public const string HttpContextItemKey = "CourseReg.CorrelationId";

    private static readonly Func<ILogger, string, IDisposable?> BeginCorrelationScope =
        LoggerMessage.DefineScope<string>("CorrelationId:{CorrelationId}");

    private readonly RequestDelegate _next;
    private readonly ILogger<CorrelationIdMiddleware> _logger;

    public CorrelationIdMiddleware(RequestDelegate next, ILogger<CorrelationIdMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        string? incoming = context.Request.Headers[HeaderName].FirstOrDefault();
        string correlationId = IsValidCorrelationId(incoming)
            ? incoming!
            : Guid.NewGuid().ToString("N");

        context.Items[HttpContextItemKey] = correlationId;
        context.TraceIdentifier = correlationId;
        context.Response.OnStarting(() =>
        {
            context.Response.Headers[HeaderName] = correlationId;
            return Task.CompletedTask;
        });

        // Dùng DefineScope với message template để tránh CA1848 và hiển thị rõ giá trị trên Simple/JSON console formatter.
        using (BeginCorrelationScope(_logger, correlationId))
        {
            await _next(context);
        }
    }

    private static bool IsValidCorrelationId(string? value) =>
        !string.IsNullOrWhiteSpace(value) && CorrelationIdPattern().IsMatch(value);

    // Chỉ chấp nhận ký tự an toàn để tránh log forging và response header injection.
    [GeneratedRegex("^[A-Za-z0-9._-]{1,64}$")]
    private static partial Regex CorrelationIdPattern();
}
