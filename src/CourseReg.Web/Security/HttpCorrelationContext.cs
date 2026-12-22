using CourseReg.Contracts.Common;

namespace CourseReg.Web.Security;

// Cung cấp mã tương quan của request hiện tại qua IHttpContextAccessor.
public sealed class HttpCorrelationContext : ICorrelationContext
{
    private readonly IHttpContextAccessor _httpContextAccessor;

    public HttpCorrelationContext(IHttpContextAccessor httpContextAccessor)
    {
        _httpContextAccessor = httpContextAccessor;
    }

    public string CorrelationId
    {
        get
        {
            HttpContext? httpContext = _httpContextAccessor.HttpContext;
            if (httpContext?.Items.TryGetValue(CorrelationIdMiddleware.HttpContextItemKey, out object? value) == true
                && value is string correlationId)
            {
                return correlationId;
            }

            return httpContext?.TraceIdentifier ?? string.Empty;
        }
    }
}
