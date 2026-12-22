namespace CourseReg.Web.Security;

// Thiết lập các security header nền tảng cho mọi phản hồi HTTP.
public sealed class SecurityHeadersMiddleware
{
    private readonly RequestDelegate _next;

    public SecurityHeadersMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    public Task InvokeAsync(HttpContext context)
    {
        // Gắn header trong OnStarting để không bị ExceptionHandlerMiddleware xóa mất khi re-execute sang /Error.
        context.Response.OnStarting(() =>
        {
            IHeaderDictionary headers = context.Response.Headers;
            headers.XContentTypeOptions = "nosniff";
            headers.XFrameOptions = "DENY";
            headers["Referrer-Policy"] = "strict-origin-when-cross-origin";
            return Task.CompletedTask;
        });

        return _next(context);
    }
}
