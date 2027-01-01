using System.Security.Claims;
using CourseReg.Contracts.Identity;

namespace CourseReg.Web.Security;

// Với các handler dưới /auth/refresh, xác định chủ phiên từ cr_refresh để antiforgery token của trang cũ vẫn hợp lệ khi access JWT đã hết hạn.
// Danh tính này chỉ phục vụ kiểm CSRF: không gán ActorContext nên không cấp quyền truy cập nghiệp vụ.
public sealed class RefreshSessionMiddleware
{
    private const string AuthenticationType = "RefreshSession";

    private readonly RequestDelegate _next;

    public RefreshSessionMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    public async Task InvokeAsync(HttpContext context, IIdentityAuthService authService)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(authService);

        if (context.Request.Path.StartsWithSegments(IdentityConstants.RefreshCookiePath, StringComparison.OrdinalIgnoreCase)
            && context.Request.Cookies.TryGetValue(IdentityConstants.RefreshCookieName, out string? refreshToken)
            && !string.IsNullOrWhiteSpace(refreshToken))
        {
            RefreshSessionInfo? session = await authService.FindRefreshSessionAsync(refreshToken, context.RequestAborted);
            if (session is not null)
            {
                context.SetRefreshSession(session);

                if (context.User.Identity?.IsAuthenticated != true)
                {
                    context.User = new ClaimsPrincipal(new ClaimsIdentity(
                        [new Claim(IdentityConstants.SubjectClaimType, session.UserId.ToString("D"))],
                        AuthenticationType));
                }
            }
        }

        await _next(context);
    }
}
