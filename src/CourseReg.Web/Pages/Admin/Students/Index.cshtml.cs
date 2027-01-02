using CourseReg.Contracts.Common;
using CourseReg.Contracts.Identity;
using CourseReg.Web.Presentation;
using CourseReg.Web.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace CourseReg.Web.Pages.Admin.Students;

// Màn hình A-04 tra cứu tài khoản Sinh viên theo MSSV trong phạm vi quyền Admin hiện hành.
[Authorize(Policy = AuthorizationPolicies.AdminOnly)]
public sealed class IndexModel : PageModel
{
    public const int DefaultPageSize = 20;

    private readonly IAdminStudentAccountService _adminStudentAccountService;

    public IndexModel(IAdminStudentAccountService adminStudentAccountService)
    {
        _adminStudentAccountService = adminStudentAccountService;
    }

    [BindProperty(SupportsGet = true)]
    public string? Query { get; set; }

    // Không dùng tên "page": Razor Pages dành riêng cho route value nên query string cùng tên bị bỏ qua.
    [BindProperty(SupportsGet = true, Name = "pageNumber")]
    public int PageNumber { get; set; } = 1;

    [TempData]
    public string? StatusMessage { get; set; }

    [TempData]
    public string? ErrorMessage { get; set; }

    public PagedStudentResult? Result { get; private set; }

    public string? PageError { get; private set; }

    public bool HasQuery => !string.IsNullOrWhiteSpace(Query);

    public int TotalPages =>
        Result is null || Result.TotalCount == 0
            ? 1
            : (int)Math.Ceiling((double)Result.TotalCount / Result.PageSize);

    public string CurrentReturnUrl => BuildPageUrl(PageNumber);

    public async Task<IActionResult> OnGetAsync(CancellationToken cancellationToken)
    {
        ApplyNoStoreHeaders();

        ActorContext? actor = HttpContext.GetActorContext();
        if (actor is null)
        {
            return Challenge();
        }

        Query = string.IsNullOrWhiteSpace(Query) ? null : Query.Trim();

        if (!ModelState.IsValid || PageNumber < 1)
        {
            Response.StatusCode = StatusCodes.Status400BadRequest;
            PageError = AdminStudentMessages.InvalidPagination;
            return Page();
        }

        OperationResult<PagedStudentResult> result = await _adminStudentAccountService.SearchStudentsAsync(
            actor,
            Query,
            PageNumber,
            DefaultPageSize,
            cancellationToken);

        if (!result.IsSuccess || result.Value is null)
        {
            string? errorCode = result.Error?.Code;
            Response.StatusCode = errorCode switch
            {
                CommonErrorCodes.Forbidden => StatusCodes.Status403Forbidden,
                IdentityErrorCodes.InvalidInput => StatusCodes.Status400BadRequest,
                _ => StatusCodes.Status500InternalServerError
            };

            PageError = errorCode switch
            {
                CommonErrorCodes.Forbidden => AdminStudentMessages.Forbidden,
                IdentityErrorCodes.InvalidInput => AdminStudentMessages.InvalidQuery,
                _ => AuthErrorMessages.UnexpectedError
            };
            return Page();
        }

        Result = result.Value;
        return Page();
    }

    public string BuildPageUrl(int targetPage)
    {
        int normalizedPage = targetPage < 1 ? 1 : targetPage;
        List<string> queryParts = [];

        if (HasQuery)
        {
            queryParts.Add($"query={Uri.EscapeDataString(Query!.Trim())}");
        }

        if (normalizedPage > 1)
        {
            queryParts.Add($"pageNumber={normalizedPage}");
        }

        return queryParts.Count == 0
            ? "/admin/students"
            : $"/admin/students?{string.Join("&", queryParts)}";
    }

    public string BuildConfirmUrl(Guid studentId, bool currentlyLocked)
    {
        string action = currentlyLocked ? "unlock" : "lock";
        string returnUrl = Uri.EscapeDataString(CurrentReturnUrl);
        return $"/admin/students/{studentId:D}/confirm?action={action}&returnUrl={returnUrl}";
    }

    private void ApplyNoStoreHeaders()
    {
        Response.Headers.CacheControl = "no-store";
        Response.Headers.Pragma = "no-cache";
    }
}
