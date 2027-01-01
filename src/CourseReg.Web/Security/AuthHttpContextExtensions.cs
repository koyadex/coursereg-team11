using CourseReg.Contracts.Common;
using CourseReg.Contracts.Identity;

namespace CourseReg.Web.Security;

// Phân biệt phương thức vận chuyển access JWT của request hiện tại để áp dụng CSRF đúng ngữ cảnh.
public enum AuthTransport
{
    None = 0,
    Bearer = 1,
    Cookie = 2
}

// Các hàm tiện ích đọc/ghi ngữ cảnh xác thực hiện hành và correlation ID trên HttpContext.
public static class AuthHttpContextExtensions
{
    public const string ActorContextItemKey = "CourseReg.ActorContext";
    public const string AuthTransportItemKey = "CourseReg.AuthTransport";
    public const string RefreshSessionItemKey = "CourseReg.RefreshSession";
    public const string AccessTokenExpiryItemKey = "CourseReg.AccessTokenExpiry";
    public const string FacultyIdClaimType = "faculty_id";

    public static void SetActorContext(this HttpContext context, ActorContext actor)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(actor);
        context.Items[ActorContextItemKey] = actor;
    }

    public static ActorContext? GetActorContext(this HttpContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        return context.Items.TryGetValue(ActorContextItemKey, out object? value) && value is ActorContext actor
            ? actor
            : null;
    }

    public static void SetAuthTransport(this HttpContext context, AuthTransport transport)
    {
        ArgumentNullException.ThrowIfNull(context);
        context.Items[AuthTransportItemKey] = transport;
    }

    public static AuthTransport GetAuthTransport(this HttpContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        return context.Items.TryGetValue(AuthTransportItemKey, out object? value) && value is AuthTransport transport
            ? transport
            : AuthTransport.None;
    }

    public static void SetRefreshSession(this HttpContext context, RefreshSessionInfo session)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(session);
        context.Items[RefreshSessionItemKey] = session;
    }

    public static RefreshSessionInfo? GetRefreshSession(this HttpContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        return context.Items.TryGetValue(RefreshSessionItemKey, out object? value)
            ? value as RefreshSessionInfo
            : null;
    }

    public static void SetAccessTokenExpiry(this HttpContext context, DateTimeOffset expiresAtUtc)
    {
        ArgumentNullException.ThrowIfNull(context);
        context.Items[AccessTokenExpiryItemKey] = expiresAtUtc;
    }

    public static DateTimeOffset? GetAccessTokenExpiry(this HttpContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        return context.Items.TryGetValue(AccessTokenExpiryItemKey, out object? value) && value is DateTimeOffset expiry
            ? expiry
            : null;
    }

    public static bool IsApiRequest(this HttpContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        return context.Request.Path.StartsWithSegments("/api", StringComparison.OrdinalIgnoreCase);
    }

    public static string GetCorrelationId(this HttpContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        if (context.Items.TryGetValue(CorrelationIdMiddleware.HttpContextItemKey, out object? value)
            && value is string correlationId)
        {
            return correlationId;
        }

        return context.TraceIdentifier;
    }
}
