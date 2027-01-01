using System.ComponentModel.DataAnnotations;
using CourseReg.Contracts.Common;
using CourseReg.Contracts.Identity;
using CourseReg.Web.Presentation;
using CourseReg.Web.Security;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace CourseReg.Web.Pages.Identity;

// Xử lý đăng nhập Razor Pages bằng cookie bảo mật HttpOnly/Secure/SameSite=Strict và antiforgery mặc định theo ADR-05.
[LoginRateLimited]
public sealed class LoginModel : PageModel
{
    private readonly IIdentityAuthService _authService;
    private readonly LoginAccountRateLimiter _accountRateLimiter;

    public LoginModel(IIdentityAuthService authService, LoginAccountRateLimiter accountRateLimiter)
    {
        _authService = authService;
        _accountRateLimiter = accountRateLimiter;
    }

    [BindProperty]
    public LoginInputModel Input { get; set; } = new();

    [BindProperty(SupportsGet = true)]
    public string? ReturnUrl { get; set; }

    public string? StatusMessage { get; private set; }

    public IActionResult OnGet(string? reason = null)
    {
        if (HttpContext.GetActorContext() is not null)
        {
            return RedirectToLocal(ReturnUrl);
        }

        if (string.Equals(reason, "session-expired", StringComparison.OrdinalIgnoreCase))
        {
            StatusMessage = AuthErrorMessages.InvalidRefreshToken;
        }

        return Page();
    }

    public async Task<IActionResult> OnPostAsync(CancellationToken cancellationToken)
    {
        Response.Headers.CacheControl = "no-store";
        Response.Headers.Pragma = "no-cache";

        if (!ModelState.IsValid)
        {
            Response.StatusCode = StatusCodes.Status400BadRequest;
            return Page();
        }

        if (!await _accountRateLimiter.TryAcquireAsync(HttpContext, Input.LoginId, cancellationToken))
        {
            return new EmptyResult();
        }

        string correlationId = HttpContext.GetCorrelationId();
        OperationResult<AuthTokenPairResult> result = await _authService.AuthenticateAsync(
            Input.LoginId,
            Input.Password,
            correlationId,
            cancellationToken);

        if (result.Error?.Code == IdentityErrorCodes.AuthenticationBusy)
        {
            ModelState.AddModelError(string.Empty, AuthErrorMessages.AuthenticationBusy);
            Response.StatusCode = StatusCodes.Status503ServiceUnavailable;
            return Page();
        }

        if (!result.IsSuccess || result.Value is null)
        {
            // Thông báo lỗi chung để không tiết lộ tài khoản có tồn tại hoặc đang bị khóa hay không.
            ModelState.AddModelError(string.Empty, AuthErrorMessages.InvalidCredentials);
            Response.StatusCode = StatusCodes.Status401Unauthorized;
            return Page();
        }

        AuthCookieService.SetAuthCookies(Response, result.Value);
        return RedirectToLocal(ReturnUrl);
    }

    private IActionResult RedirectToLocal(string? returnUrl)
    {
        if (!string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl))
        {
            return LocalRedirect(returnUrl);
        }

        return RedirectToPage("/Index");
    }

    public sealed class LoginInputModel
    {
        [Display(Name = "Mã sinh viên hoặc tài khoản Admin")]
        [Required(ErrorMessage = "Vui lòng nhập mã sinh viên hoặc tài khoản Admin.")]
        [StringLength(IdentityConstants.LoginIdMaxLength, ErrorMessage = "Tài khoản không được vượt quá {1} ký tự.")]
        public string LoginId { get; set; } = string.Empty;

        [Display(Name = "Mật khẩu")]
        [Required(ErrorMessage = "Vui lòng nhập mật khẩu.")]
        [StringLength(IdentityConstants.PasswordMaxLength, ErrorMessage = "Mật khẩu không được vượt quá {1} ký tự.")]
        [DataType(DataType.Password)]
        public string Password { get; set; } = string.Empty;
    }
}
