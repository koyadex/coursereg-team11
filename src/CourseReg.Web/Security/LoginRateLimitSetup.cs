using System.Globalization;
using System.Net;
using System.Text.Json;
using System.Threading.RateLimiting;
using CourseReg.Web.Presentation;

namespace CourseReg.Web.Security;

// Cấu hình giới hạn tần suất cho endpoint đăng nhập theo IP và theo cặp (IP, loginId chuẩn hóa) để bảo vệ Argon2id khỏi quá tải bộ nhớ.
public sealed class LoginRateLimitOptions
{
    public const string SectionName = "RateLimiting:Login";

    public int IpPermitLimit { get; set; } = 10;

    public int AccountPermitLimit { get; set; } = 5;

    public int WindowSeconds { get; set; } = 60;
}

// Đọc trước loginId (giới hạn kích thước an toàn, không ghi log mật khẩu/payload) để phân vùng rate limit mà không dùng sync-over-async.
public sealed class LoginRateLimitKeyMiddleware
{
    public const string LoginIdItemKey = "CourseReg.LoginRateLimitId";
    private const int MaxJsonBodyBytes = 8192;

    private readonly RequestDelegate _next;

    public LoginRateLimitKeyMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        if (LoginRateLimitSetup.IsLoginPostRequest(context))
        {
            string? loginId = await TryExtractNormalizedLoginIdAsync(context);
            if (!string.IsNullOrWhiteSpace(loginId))
            {
                context.Items[LoginIdItemKey] = loginId;
            }
        }

        await _next(context);
    }

    private static async Task<string?> TryExtractNormalizedLoginIdAsync(HttpContext context)
    {
        try
        {
            if (context.Request.HasFormContentType)
            {
                IFormCollection form = await context.Request.ReadFormAsync(context.RequestAborted);
                string? rawFormLoginId = form["Input.LoginId"].FirstOrDefault()
                    ?? form["LoginId"].FirstOrDefault();
                return NormalizeLoginId(rawFormLoginId);
            }

            if (context.Request.ContentType?.StartsWith("application/json", StringComparison.OrdinalIgnoreCase) == true
                && context.Request.ContentLength is > 0 and <= MaxJsonBodyBytes)
            {
                context.Request.EnableBuffering();
                try
                {
                    using JsonDocument document = await JsonDocument.ParseAsync(
                        context.Request.Body,
                        cancellationToken: context.RequestAborted);

                    if (document.RootElement.ValueKind == JsonValueKind.Object)
                    {
                        foreach (JsonProperty property in document.RootElement.EnumerateObject())
                        {
                            if (string.Equals(property.Name, "loginId", StringComparison.OrdinalIgnoreCase)
                                && property.Value.ValueKind == JsonValueKind.String)
                            {
                                return NormalizeLoginId(property.Value.GetString());
                            }
                        }
                    }
                }
                finally
                {
                    context.Request.Body.Position = 0;
                }
            }
        }
        catch (Exception ex) when (ex is JsonException or InvalidDataException or FormatException)
        {
            // Bỏ qua lỗi cú pháp để endpoint xử lý và trả về 400 chuẩn hóa.
            if (context.Request.Body.CanSeek)
            {
                context.Request.Body.Position = 0;
            }
        }

        return null;
    }

    private static string? NormalizeLoginId(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw))
        {
            return null;
        }

        string trimmed = raw.Trim();
        return trimmed.Length > 64
            ? trimmed[..64].ToUpperInvariant()
            : trimmed.ToUpperInvariant();
    }
}

public static class LoginRateLimitSetup
{
    private const string ApiLoginPath = "/api/auth/login";
    private const string RazorLoginPath = "/dang-nhap";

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

        TimeSpan window = TimeSpan.FromSeconds(options.WindowSeconds);

        services.AddRateLimiter(limiterOptions =>
        {
            limiterOptions.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

            PartitionedRateLimiter<HttpContext> ipLimiter = PartitionedRateLimiter.Create<HttpContext, string>(context =>
            {
                if (!IsLoginPostRequest(context))
                {
                    return RateLimitPartition.GetNoLimiter("none");
                }

                string ipKey = GetClientIpKey(context);
                return RateLimitPartition.GetFixedWindowLimiter(
                    ipKey,
                    _ => new FixedWindowRateLimiterOptions
                    {
                        PermitLimit = options.IpPermitLimit,
                        Window = window,
                        QueueLimit = 0,
                        AutoReplenishment = true
                    });
            });

            PartitionedRateLimiter<HttpContext> accountLimiter = PartitionedRateLimiter.Create<HttpContext, string>(context =>
            {
                if (!IsLoginPostRequest(context))
                {
                    return RateLimitPartition.GetNoLimiter("none");
                }

                if (!context.Items.TryGetValue(LoginRateLimitKeyMiddleware.LoginIdItemKey, out object? value)
                    || value is not string loginId
                    || string.IsNullOrWhiteSpace(loginId))
                {
                    return RateLimitPartition.GetNoLimiter("no-login-id");
                }

                string compositeKey = $"{GetClientIpKey(context)}|{loginId}";
                return RateLimitPartition.GetFixedWindowLimiter(
                    compositeKey,
                    _ => new FixedWindowRateLimiterOptions
                    {
                        PermitLimit = options.AccountPermitLimit,
                        Window = window,
                        QueueLimit = 0,
                        AutoReplenishment = true
                    });
            });

            limiterOptions.GlobalLimiter = PartitionedRateLimiter.CreateChained(ipLimiter, accountLimiter);

            limiterOptions.OnRejected = async (rejectedContext, cancellationToken) =>
            {
                HttpContext httpContext = rejectedContext.HttpContext;
                if (rejectedContext.Lease.TryGetMetadata(MetadataName.RetryAfter, out TimeSpan retryAfter))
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
            };
        });

        return services;
    }

    public static bool IsLoginPostRequest(HttpContext context) =>
        HttpMethods.IsPost(context.Request.Method)
        && (context.Request.Path.Equals(ApiLoginPath, StringComparison.OrdinalIgnoreCase)
            || context.Request.Path.Equals(RazorLoginPath, StringComparison.OrdinalIgnoreCase));

    private static string GetClientIpKey(HttpContext context) =>
        context.Connection.RemoteIpAddress?.ToString() ?? "unknown";
}
