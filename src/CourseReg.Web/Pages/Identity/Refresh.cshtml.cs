using CourseReg.Contracts.Common;
using CourseReg.Contracts.Identity;
using CourseReg.Web.Presentation;
using CourseReg.Web.Security;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace CourseReg.Web.Pages.Identity;

// Handler xoay vòng refresh token qua cookie cr_refresh (Path=/auth/refresh) kèm antiforgery bắt buộc theo ADR-05.
public sealed class RefreshModel : PageModel
{
    private readonly IIdentityAuthService _authService;

    public RefreshModel(IIdentityAuthService authService)
    {
        _authService = authService;
    }

    public IActionResult OnGet() => RedirectToPage("/Identity/Login");

    public async Task<IActionResult> OnPostAsync(
        string? returnUrl = null,
        CancellationToken cancellationToken = default)
    {
        Response.Headers.CacheControl = "no-store";
        Response.Headers.Pragma = "no-cache";

        bool expectsJson = PrefersJsonResponse();
        if (!Request.Cookies.TryGetValue(IdentityConstants.RefreshCookieName, out string? refreshToken)
            || string.IsNullOrWhiteSpace(refreshToken))
        {
            return HandleInvalidRefresh(expectsJson);
        }

        string correlationId = HttpContext.GetCorrelationId();
        OperationResult<AuthTokenPairResult> result = await _authService.RefreshAsync(
            refreshToken,
            correlationId,
            cancellationToken);

        if (!result.IsSuccess || result.Value is null)
        {
            return HandleInvalidRefresh(expectsJson);
        }

        AuthCookieService.SetAuthCookies(Response, result.Value);

        if (expectsJson)
        {
            // Không trả token thô vào JSON body trong luồng cookie của trình duyệt.
            return new JsonResult(new
            {
                expiresAtUtc = result.Value.AccessTokenExpiresAtUtc,
                refreshIdleExpiresAtUtc = result.Value.RefreshIdleExpiresAtUtc,
                refreshAbsoluteExpiresAtUtc = result.Value.RefreshAbsoluteExpiresAtUtc
            });
        }

        if (!string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl))
        {
            return LocalRedirect(returnUrl);
        }

        return RedirectToPage("/Index");
    }

    private IActionResult HandleInvalidRefresh(bool expectsJson)
    {
        AuthCookieService.ClearAuthCookies(Response);

        if (expectsJson)
        {
            ProblemDetails problem = ApiProblemDetailsWriter.Create(
                HttpContext,
                StatusCodes.Status401Unauthorized,
                "Unauthorized",
                AuthErrorMessages.InvalidRefreshToken);

            return new ObjectResult(problem)
            {
                StatusCode = StatusCodes.Status401Unauthorized,
                ContentTypes = { ApiProblemDetailsWriter.ContentType }
            };
        }

        return RedirectToPage("/Identity/Login", new { reason = "session-expired" });
    }

    private bool PrefersJsonResponse() =>
        Request.Headers.Accept.Any(value =>
            value is not null && value.Contains("application/json", StringComparison.OrdinalIgnoreCase));
}
