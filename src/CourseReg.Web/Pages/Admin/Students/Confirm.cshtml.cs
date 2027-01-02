using CourseReg.Contracts.Common;
using CourseReg.Contracts.Identity;
using CourseReg.Web.Presentation;
using CourseReg.Web.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace CourseReg.Web.Pages.Admin.Students;

// Bước xác nhận phía server cho thao tác khóa/mở khóa tài khoản Sinh viên (không yêu cầu JavaScript).
[Authorize(Policy = AuthorizationPolicies.AdminOnly)]
public sealed class ConfirmModel : PageModel
{
    private const string DefaultReturnUrl = "/admin/students";

    private readonly IAdminStudentAccountService _adminStudentAccountService;

    public ConfirmModel(IAdminStudentAccountService adminStudentAccountService)
    {
        _adminStudentAccountService = adminStudentAccountService;
    }

    [BindProperty(SupportsGet = true)]
    public Guid StudentId { get; set; }

    [BindProperty(SupportsGet = true, Name = "action")]
    public string? ActionName { get; set; }

    [BindProperty(SupportsGet = true)]
    public string? ReturnUrl { get; set; }

    public StudentAccountListItem? TargetStudent { get; private set; }

    public bool TargetLocked { get; private set; }

    public string? ErrorMessage { get; private set; }

    public string SafeReturnUrl => ResolveSafeReturnUrl(ReturnUrl);

    public async Task<IActionResult> OnGetAsync(CancellationToken cancellationToken)
    {
        ApplyNoStoreHeaders();

        ActorContext? actor = HttpContext.GetActorContext();
        if (actor is null)
        {
            return Challenge();
        }

        if (StudentId == Guid.Empty)
        {
            Response.StatusCode = StatusCodes.Status400BadRequest;
            ErrorMessage = AdminStudentMessages.InvalidStudentId;
            return Page();
        }

        if (!TryParseAction(ActionName, out bool targetLocked))
        {
            Response.StatusCode = StatusCodes.Status400BadRequest;
            ErrorMessage = AdminStudentMessages.InvalidAction;
            return Page();
        }

        TargetLocked = targetLocked;

        OperationResult<StudentAccountListItem> result = await _adminStudentAccountService.GetStudentSummaryAsync(
            actor,
            StudentId,
            cancellationToken);

        if (!result.IsSuccess || result.Value is null)
        {
            ApplyFailureResult(result.Error?.Code);
            return Page();
        }

        TargetStudent = result.Value;
        return Page();
    }

    public async Task<IActionResult> OnPostAsync(CancellationToken cancellationToken)
    {
        ApplyNoStoreHeaders();

        ActorContext? actor = HttpContext.GetActorContext();
        if (actor is null)
        {
            return Challenge();
        }

        if (StudentId == Guid.Empty)
        {
            Response.StatusCode = StatusCodes.Status400BadRequest;
            ErrorMessage = AdminStudentMessages.InvalidStudentId;
            return Page();
        }

        if (!TryParseAction(ActionName, out bool targetLocked))
        {
            Response.StatusCode = StatusCodes.Status400BadRequest;
            ErrorMessage = AdminStudentMessages.InvalidAction;
            return Page();
        }

        TargetLocked = targetLocked;

        OperationResult<StudentAccountListItem> result = await _adminStudentAccountService.SetStudentLockAsync(
            actor,
            StudentId,
            targetLocked,
            cancellationToken);

        if (result.IsSuccess && result.Value is not null)
        {
            TempData["StatusMessage"] = targetLocked
                ? AdminStudentMessages.LockedSuccess(result.Value.StudentCode)
                : AdminStudentMessages.UnlockedSuccess(result.Value.StudentCode);
            return LocalRedirect(SafeReturnUrl);
        }

        ApplyFailureResult(result.Error?.Code);
        return Page();
    }

    private void ApplyFailureResult(string? errorCode)
    {
        // Tuyệt đối không giữ hoặc hiển thị thông tin tài khoản mục tiêu khi từ chối quyền (403) hoặc không tìm thấy (404).
        TargetStudent = null;
        Response.StatusCode = errorCode switch
        {
            CommonErrorCodes.Forbidden => StatusCodes.Status403Forbidden,
            IdentityErrorCodes.AccountNotFound => StatusCodes.Status404NotFound,
            IdentityErrorCodes.InvalidInput => StatusCodes.Status400BadRequest,
            _ => StatusCodes.Status500InternalServerError
        };

        ErrorMessage = errorCode switch
        {
            CommonErrorCodes.Forbidden => AdminStudentMessages.Forbidden,
            IdentityErrorCodes.AccountNotFound => AdminStudentMessages.StudentNotFound,
            IdentityErrorCodes.InvalidInput => AdminStudentMessages.InvalidAction,
            _ => AuthErrorMessages.UnexpectedError
        };
    }

    private static bool TryParseAction(string? action, out bool targetLocked)
    {
        if (string.Equals(action, "lock", StringComparison.OrdinalIgnoreCase))
        {
            targetLocked = true;
            return true;
        }

        if (string.Equals(action, "unlock", StringComparison.OrdinalIgnoreCase))
        {
            targetLocked = false;
            return true;
        }

        targetLocked = false;
        return false;
    }

    private string ResolveSafeReturnUrl(string? candidate)
    {
        if (string.IsNullOrWhiteSpace(candidate) || !Url.IsLocalUrl(candidate))
        {
            return DefaultReturnUrl;
        }

        // Chỉ cho phép quay về danh sách /admin/students (có thể kèm query string) để tránh open redirect hoặc lặp trang confirm.
        if (candidate.Equals(DefaultReturnUrl, StringComparison.OrdinalIgnoreCase)
            || candidate.StartsWith($"{DefaultReturnUrl}?", StringComparison.OrdinalIgnoreCase))
        {
            return candidate;
        }

        return DefaultReturnUrl;
    }

    private void ApplyNoStoreHeaders()
    {
        Response.Headers.CacheControl = "no-store";
        Response.Headers.Pragma = "no-cache";
    }
}
