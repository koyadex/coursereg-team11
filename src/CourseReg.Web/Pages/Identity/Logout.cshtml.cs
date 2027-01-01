using CourseReg.Contracts.Common;
using CourseReg.Contracts.Identity;
using CourseReg.Web.Security;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace CourseReg.Web.Pages.Identity;

// Thu hồi family phiên hiện tại và xóa cả hai cookie xác thực qua POST có antiforgery.
public sealed class LogoutModel : PageModel
{
    private readonly IIdentityAuthService _authService;

    public LogoutModel(IIdentityAuthService authService)
    {
        _authService = authService;
    }

    public IActionResult OnGet() => RedirectToPage("/Index");

    public async Task<IActionResult> OnPostAsync(CancellationToken cancellationToken)
    {
        Response.Headers.CacheControl = "no-store";
        Response.Headers.Pragma = "no-cache";

        ActorContext? actor = HttpContext.GetActorContext();
        if (actor is not null)
        {
            string correlationId = HttpContext.GetCorrelationId();
            await _authService.LogoutAsync(actor.SessionId, correlationId, cancellationToken);
        }

        AuthCookieService.ClearAuthCookies(Response);
        return RedirectToPage("/Identity/Login");
    }
}
