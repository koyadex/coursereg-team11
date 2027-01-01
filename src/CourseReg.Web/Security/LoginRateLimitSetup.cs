using System.Globalization;
using System.Net;
using System.Threading.RateLimiting;
using CourseReg.Web.Presentation;
using Microsoft.Extensions.Options;

namespace CourseReg.Web.Security;

// Cấu hình giới hạn tần suất cho endpoint đăng nhập theo IP và theo cặp (IP, loginId chuẩn hóa) để bảo vệ Argon2id khỏi quá tải bộ nhớ.
public sealed class LoginRateLimitOptions
{
    public const string SectionName = "RateLimiting:Login";

    public int IpPermitLimit { get; set; } = 10;

    public int AccountPermitLimit { get; set; } = 5;

    public int WindowSeconds { get; set; } = 60;
}

// Đánh dấu endpoint đăng nhập; limiter dựa vào endpoint đã định tuyến nên biến thể URL (dấu / cuối, hoa/thường) không né được.
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]
public sealed class LoginRateLimitedAttribute : Attribute;

// Giới hạn theo (IP, loginId), gọi sau model binding để luôn dùng đúng loginId mà thao tác đăng nhập xử lý.
public sealed class LoginAccountRateLimiter : IDisposable
{
    private readonly PartitionedRateLimiter<string> _limiter;

    public LoginAccountRateLimiter(IOptions<LoginRateLimitOptions> options)
    {
        ArgumentNullException.ThrowIfNull(options);
        LoginRateLimitOptions value = options.Value;
        _limiter = PartitionedRateLimiter.Create<string, string>(key =>
            RateLimitPartition.GetFixedWindowLimiter(key, _ => LoginRateLimitSetup.CreateWindow(value.AccountPermitLimit, value)));
    }

    // Trả về false và ghi sẵn phản hồi 429 khi vượt giới hạn.
    public async Task<bool> TryAcquireAsync(HttpContext context, string loginId, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentException.ThrowIfNullOrWhiteSpace(loginId);

        string key = $"{LoginRateLimitSetup.GetClientIpKey(context)}|{loginId.Trim().ToUpperInvariant()}";
        using RateLimitLease lease = _limiter.AttemptAcquire(key);
        if (lease.IsAcquired)
        {
            return true;
        }

        await LoginRateLimitSetup.WriteRejectionAsync(context, lease, cancellationToken);
        return false;
    }

    public void Dispose() => _limiter.Dispose();
}

public static class LoginRateLimitSetup
{
    public static IServiceCollection AddLoginRateLimiting(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        LoginRateLimitOptions options = new();
        configuration.GetSection(LoginRateLimitOptions.SectionName).Bind(options);

        if (options.IpPermitLimit < 1 || options.AccountPermitLimit < 1 || options.WindowSeconds < 1)
        {
            throw new InvalidOperationException(
                "RateLimiting:Login permit limits and window seconds must be positive integers.");
        }

        services.AddSingleton(Options.Create(options));
        services.AddSingleton<LoginAccountRateLimiter>();

        services.AddRateLimiter(limiterOptions =>
        {
            limiterOptions.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            limiterOptions.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(context =>
                IsLoginPostRequest(context)
                    ? RateLimitPartition.GetFixedWindowLimiter(
                        GetClientIpKey(context),
                        _ => CreateWindow(options.IpPermitLimit, options))
                    : RateLimitPartition.GetNoLimiter("none"));

            limiterOptions.OnRejected = async (rejectedContext, cancellationToken) =>
                await WriteRejectionAsync(rejectedContext.HttpContext, rejectedContext.Lease, cancellationToken);
        });

        return services;
    }

    internal static FixedWindowRateLimiterOptions CreateWindow(int permitLimit, LoginRateLimitOptions options) => new()
    {
        PermitLimit = permitLimit,
        Window = TimeSpan.FromSeconds(options.WindowSeconds),
        QueueLimit = 0,
        AutoReplenishment = true
    };

    internal static string GetClientIpKey(HttpContext context) =>
        context.Connection.RemoteIpAddress?.ToString() ?? "unknown";

    internal static async Task WriteRejectionAsync(
        HttpContext httpContext,
        RateLimitLease lease,
        CancellationToken cancellationToken)
    {
        if (lease.TryGetMetadata(MetadataName.RetryAfter, out TimeSpan retryAfter))
        {
            int seconds = Math.Max(1, (int)Math.Ceiling(retryAfter.TotalSeconds));
            httpContext.Response.Headers.RetryAfter = seconds.ToString(CultureInfo.InvariantCulture);
        }

        if (httpContext.IsApiRequest())
        {
            await ApiProblemDetailsWriter.WriteAsync(
                httpContext,
                StatusCodes.Status429TooManyRequests,
                "Too Many Requests",
                AuthErrorMessages.TooManyRequests,
                cancellationToken);
            return;
        }

        string correlationId = WebUtility.HtmlEncode(httpContext.GetCorrelationId());
        string message = WebUtility.HtmlEncode(AuthErrorMessages.TooManyRequests);

        httpContext.Response.StatusCode = StatusCodes.Status429TooManyRequests;
        httpContext.Response.ContentType = "text/html; charset=utf-8";
        await httpContext.Response.WriteAsync(
            $"""
            <!DOCTYPE html>
            <html lang="vi">
            <head><meta charset="utf-8" /><title>Quá nhiều yêu cầu — CourseReg</title></head>
            <body>
              <main>
                <h1>Quá nhiều yêu cầu</h1>
                <p>{message}</p>
                <p>Mã hỗ trợ: <code>{correlationId}</code></p>
                <p><a href="/dang-nhap">Quay lại trang đăng nhập</a></p>
              </main>
            </body>
            </html>
            """,
            cancellationToken);
    }

    private static bool IsLoginPostRequest(HttpContext context) =>
        HttpMethods.IsPost(context.Request.Method)
        && context.GetEndpoint()?.Metadata.GetMetadata<LoginRateLimitedAttribute>() is not null;
}
