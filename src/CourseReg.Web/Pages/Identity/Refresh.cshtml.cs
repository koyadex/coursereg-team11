using CourseReg.Contracts.Common;
using CourseReg.Contracts.Identity;
using CourseReg.Web.Presentation;
using CourseReg.Web.Security;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace CourseReg.Web.Pages.Identity;

// Handler xoay vòng refresh token qua cookie cr_refresh (Path=/auth/refresh) kèm antiforgery bắt buộc theo ADR-05.
// Tắt bộ lọc antiforgery mặc định để trả 401 đúng nghĩa khi không còn phiên; OnPostAsync tự kiểm CSRF trước khi xoay vòng.
[IgnoreAntiforgeryToken]
public sealed class RefreshModel : PageModel
{
    private readonly IIdentityAuthService _authService;
    private readonly IAntiforgery _antiforgery;
    private readonly IClock _clock;

    public RefreshModel(IIdentityAuthService authService, IAntiforgery antiforgery, IClock clock)
    {
        _authService = authService;
        _antiforgery = antiforgery;
        _clock = clock;
    }

    public string ReturnUrl { get; private set; } = "/";

    // Trang trung gian: trình duyệt còn cr_refresh thì tự POST để lấy access JWT mới, không phải nhập lại mật khẩu.
    public IActionResult OnGet(string? returnUrl = null)
    {
        ApplyNoStoreHeaders();
        ReturnUrl = GetSafeReturnUrl(returnUrl);

        if (HttpContext.GetActorContext() is not null)
        {
            return LocalRedirect(ReturnUrl);
        }

        return HttpContext.GetRefreshSession() is null
            ? RedirectToPage("/Identity/Login", new { returnUrl = ReturnUrl })
            : Page();
    }

    public async Task<IActionResult> OnPostAsync(
        string? returnUrl = null,
        CancellationToken cancellationToken = default)
    {
        ApplyNoStoreHeaders();
        ReturnUrl = GetSafeReturnUrl(returnUrl);

        bool expectsJson = PrefersJsonResponse();
        if (!Request.Cookies.TryGetValue(IdentityConstants.RefreshCookieName, out string? refreshToken)
            || string.IsNullOrWhiteSpace(refreshToken))
        {
            // Không xóa cookie: request có thể đến từ site khác (SameSite=Strict nên không kèm cookie).
            return InvalidRefresh(expectsJson);
        }

        if (HttpContext.GetRefreshSession() is null)
        {
            AuthCookieService.ClearAuthCookies(Response);
            return InvalidRefresh(expectsJson);
        }

        if (!await _antiforgery.IsRequestValidAsync(HttpContext))
        {
            return BadRequest();
        }

        string correlationId = HttpContext.GetCorrelationId();
        OperationResult<AuthTokenPairResult> result = await _authService.RefreshAsync(
            refreshToken,
            correlationId,
            cancellationToken);

        if (!result.IsSuccess || result.Value is null)
        {
            AuthCookieService.ClearAuthCookies(Response);
            return InvalidRefresh(expectsJson);
        }

        AuthCookieService.SetAuthCookies(Response, result.Value);

        if (expectsJson)
        {
            // Không trả token thô vào JSON body trong luồng cookie của trình duyệt.
            return new JsonResult(new
            {
                expiresAtUtc = result.Value.AccessTokenExpiresAtUtc,
                expiresInSeconds = (int)(result.Value.AccessTokenExpiresAtUtc - _clock.UtcNow).TotalSeconds,
                refreshIdleExpiresAtUtc = result.Value.RefreshIdleExpiresAtUtc,
                refreshAbsoluteExpiresAtUtc = result.Value.RefreshAbsoluteExpiresAtUtc
            });
        }

        return LocalRedirect(ReturnUrl);
    }

    private IActionResult InvalidRefresh(bool expectsJson)
    {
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

        return RedirectToPage("/Identity/Login", new { reason = "session-expired", returnUrl = ReturnUrl });
    }

    private void ApplyNoStoreHeaders()
    {
        Response.Headers.CacheControl = "no-store";
        Response.Headers.Pragma = "no-cache";
    }

    private string GetSafeReturnUrl(string? returnUrl) =>
        !string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl) ? returnUrl : "/";

    private bool PrefersJsonResponse() =>
        Request.Headers.Accept.Any(value =>
            value is not null && value.Contains("application/json", StringComparison.OrdinalIgnoreCase));
}
