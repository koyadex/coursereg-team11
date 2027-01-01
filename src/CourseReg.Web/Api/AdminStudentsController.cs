using CourseReg.Contracts.Common;
using CourseReg.Contracts.Identity;
using CourseReg.Web.Presentation;
using CourseReg.Web.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CourseReg.Web.Api;

// REST API tra cứu và khóa/mở khóa tài khoản Sinh viên cho Admin theo docs/03-design.md §4.3 và ADR-05.
// Không gắn [Produces] ở cấp class để tránh ghi đè kiểu application/problem+json trên các phản hồi lỗi.
[ApiController]
[Route("api/admin/students")]
[Authorize(Policy = AuthorizationPolicies.AdminOnly)]
public sealed class AdminStudentsController : ControllerBase
{
    public const int DefaultPage = 1;
    public const int DefaultPageSize = 20;
    public const int MaxPageSize = 100;

    private readonly IAdminStudentAccountService _adminStudentAccountService;

    public AdminStudentsController(IAdminStudentAccountService adminStudentAccountService)
    {
        _adminStudentAccountService = adminStudentAccountService;
    }

    [HttpGet]
    [ProducesResponseType<PagedStudentResult>(StatusCodes.Status200OK, "application/json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest, ApiProblemDetailsWriter.ContentType)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized, ApiProblemDetailsWriter.ContentType)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden, ApiProblemDetailsWriter.ContentType)]
    public async Task<IActionResult> SearchAsync(
        [FromQuery] string? query = null,
        [FromQuery] int page = DefaultPage,
        [FromQuery] int pageSize = DefaultPageSize,
        CancellationToken cancellationToken = default)
    {
        ApplyNoStoreHeaders();

        ActorContext? actor = HttpContext.GetActorContext();
        if (actor is null)
        {
            return ProblemResult(
                StatusCodes.Status401Unauthorized,
                "Unauthorized",
                AuthErrorMessages.SessionInvalid);
        }

        if (page < 1 || pageSize is < 1 or > MaxPageSize)
        {
            return ProblemResult(
                StatusCodes.Status400BadRequest,
                "Bad Request",
                AdminStudentMessages.InvalidPagination);
        }

        OperationResult<PagedStudentResult> result = await _adminStudentAccountService.SearchStudentsAsync(
            actor,
            query,
            page,
            pageSize,
            cancellationToken);

        if (!result.IsSuccess || result.Value is null)
        {
            return MapFailure(result.Error?.Code, AdminStudentMessages.InvalidPagination);
        }

        return Ok(result.Value);
    }

    [HttpPatch("{studentId:guid}/lock")]
    [ProducesResponseType<StudentAccountListItem>(StatusCodes.Status200OK, "application/json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest, ApiProblemDetailsWriter.ContentType)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized, ApiProblemDetailsWriter.ContentType)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden, ApiProblemDetailsWriter.ContentType)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, ApiProblemDetailsWriter.ContentType)]
    public async Task<IActionResult> SetLockAsync(
        [FromRoute] Guid studentId,
        [FromBody] SetStudentLockRequest? request,
        CancellationToken cancellationToken = default)
    {
        ApplyNoStoreHeaders();

        ActorContext? actor = HttpContext.GetActorContext();
        if (actor is null)
        {
            return ProblemResult(
                StatusCodes.Status401Unauthorized,
                "Unauthorized",
                AuthErrorMessages.SessionInvalid);
        }

        if (studentId == Guid.Empty)
        {
            return ProblemResult(
                StatusCodes.Status400BadRequest,
                "Bad Request",
                AdminStudentMessages.InvalidStudentId);
        }

        if (request is null || request.IsLocked is null)
        {
            return ProblemResult(
                StatusCodes.Status400BadRequest,
                "Bad Request",
                AdminStudentMessages.InvalidLockRequest);
        }

        OperationResult<StudentAccountListItem> result = await _adminStudentAccountService.SetStudentLockAsync(
            actor,
            studentId,
            request.IsLocked.Value,
            cancellationToken);

        if (!result.IsSuccess || result.Value is null)
        {
            return MapFailure(result.Error?.Code, AdminStudentMessages.InvalidLockRequest);
        }

        return Ok(result.Value);
    }

    private ObjectResult MapFailure(string? errorCode, string invalidInputDetail) => errorCode switch
    {
        CommonErrorCodes.Forbidden => ProblemResult(
            StatusCodes.Status403Forbidden,
            "Forbidden",
            AdminStudentMessages.Forbidden),
        IdentityErrorCodes.AccountNotFound => ProblemResult(
            StatusCodes.Status404NotFound,
            "Not Found",
            AdminStudentMessages.StudentNotFound),
        IdentityErrorCodes.InvalidInput => ProblemResult(
            StatusCodes.Status400BadRequest,
            "Bad Request",
            invalidInputDetail),
        _ => ProblemResult(
            StatusCodes.Status500InternalServerError,
            "Internal Server Error",
            AuthErrorMessages.UnexpectedError)
    };

    private ObjectResult ProblemResult(int statusCode, string title, string detail)
    {
        ProblemDetails problem = ApiProblemDetailsWriter.Create(HttpContext, statusCode, title, detail);
        // Ép kiểu media application/problem+json theo chuẩn RFC 9457 thay vì đàm phán sang application/json.
        return new ObjectResult(problem)
        {
            StatusCode = statusCode,
            ContentTypes = { ApiProblemDetailsWriter.ContentType }
        };
    }

    private void ApplyNoStoreHeaders()
    {
        Response.Headers.CacheControl = "no-store";
        Response.Headers.Pragma = "no-cache";
    }
}
