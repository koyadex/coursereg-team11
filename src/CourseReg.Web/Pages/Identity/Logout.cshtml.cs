using CourseReg.Contracts.Identity;
using CourseReg.Web.Security;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace CourseReg.Web.Pages.Identity;

// Thu hồi family phiên hiện tại và xóa cả hai cookie xác thực qua POST có antiforgery.
// Giao diện dùng RefreshScopedRoute để trình duyệt gửi kèm cr_refresh, nhờ đó đăng xuất được cả khi access JWT đã hết hạn.
[IgnoreAntiforgeryToken]
public sealed class LogoutModel : PageModel
{
    public const string RefreshScopedRoute = IdentityConstants.RefreshCookiePath + "/dang-xuat";

    private readonly IIdentityAuthService _authService;
    private readonly IAntiforgery _antiforgery;

    public LogoutModel(IIdentityAuthService authService, IAntiforgery antiforgery)
    {
        _authService = authService;
        _antiforgery = antiforgery;
    }

    public IActionResult OnGet() => RedirectToPage("/Index");

    public async Task<IActionResult> OnPostAsync(CancellationToken cancellationToken)
    {
        Response.Headers.CacheControl = "no-store";
        Response.Headers.Pragma = "no-cache";

        Guid? sessionId = HttpContext.GetActorContext()?.SessionId ?? HttpContext.GetRefreshSession()?.SessionId;
        if (sessionId is null)
        {
            // Không còn phiên nào để thu hồi (ví dụ đã đăng xuất ở tab khác).
            return RedirectToPage("/Identity/Login");
        }

        if (!await _antiforgery.IsRequestValidAsync(HttpContext))
        {
            return BadRequest();
        }

        await _authService.LogoutAsync(sessionId.Value, HttpContext.GetCorrelationId(), cancellationToken);

        AuthCookieService.ClearAuthCookies(Response);
        return RedirectToPage("/Identity/Login");
    }
}
