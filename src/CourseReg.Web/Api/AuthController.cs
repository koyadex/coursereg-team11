using CourseReg.Contracts.Common;
using CourseReg.Contracts.Identity;
using CourseReg.Web.Presentation;
using CourseReg.Web.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CourseReg.Web.Api;

// Phản hồi JSON cặp token sau khi đăng nhập hoặc xoay vòng refresh token thành công.
public sealed record AuthTokenResponse(
    string AccessToken,
    string RefreshToken,
    DateTimeOffset ExpiresAtUtc,
    DateTimeOffset RefreshIdleExpiresAtUtc,
    DateTimeOffset RefreshAbsoluteExpiresAtUtc,
    AuthenticatedUserView User);

// REST API xác thực JWT/refresh theo docs/03-design.md §4.3 và ADR-05.
[ApiController]
[Route("api/auth")]
public sealed class AuthController : ControllerBase
{
    private readonly IIdentityAuthService _authService;
    private readonly LoginAccountRateLimiter _accountRateLimiter;

    public AuthController(IIdentityAuthService authService, LoginAccountRateLimiter accountRateLimiter)
    {
        _authService = authService;
        _accountRateLimiter = accountRateLimiter;
    }

    [HttpPost("login")]
    [AllowAnonymous]
    [LoginRateLimited]
    [ProducesResponseType<AuthTokenResponse>(StatusCodes.Status200OK, "application/json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest, ApiProblemDetailsWriter.ContentType)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized, ApiProblemDetailsWriter.ContentType)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status429TooManyRequests, ApiProblemDetailsWriter.ContentType)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status503ServiceUnavailable, ApiProblemDetailsWriter.ContentType)]
    public async Task<IActionResult> LoginAsync(
        [FromBody] LoginRequest? request,
        CancellationToken cancellationToken)
    {
        ApplyNoStoreHeaders();

        if (request is null
            || string.IsNullOrWhiteSpace(request.LoginId)
            || request.LoginId.Trim().Length > IdentityConstants.LoginIdMaxLength
            || string.IsNullOrEmpty(request.Password)
            || request.Password.Length > IdentityConstants.PasswordMaxLength)
        {
            return ProblemResult(
                StatusCodes.Status400BadRequest,
                "Bad Request",
                AuthErrorMessages.InvalidInput);
        }

        if (!await _accountRateLimiter.TryAcquireAsync(HttpContext, request.LoginId, cancellationToken))
        {
            return new EmptyResult();
        }

        string correlationId = HttpContext.GetCorrelationId();
        OperationResult<AuthTokenPairResult> result = await _authService.AuthenticateAsync(
            request.LoginId,
            request.Password,
            correlationId,
            cancellationToken);

        if (result.Error?.Code == IdentityErrorCodes.AuthenticationBusy)
        {
            return ProblemResult(
                StatusCodes.Status503ServiceUnavailable,
                "Service Unavailable",
                AuthErrorMessages.AuthenticationBusy);
        }

        if (!result.IsSuccess || result.Value is null)
        {
            return ProblemResult(
                StatusCodes.Status401Unauthorized,
                "Unauthorized",
                AuthErrorMessages.InvalidCredentials);
        }

        return Ok(MapTokenResponse(result.Value));
    }

    [HttpPost("refresh")]
    [AllowAnonymous]
    [ProducesResponseType<AuthTokenResponse>(StatusCodes.Status200OK, "application/json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest, ApiProblemDetailsWriter.ContentType)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized, ApiProblemDetailsWriter.ContentType)]
    public async Task<IActionResult> RefreshAsync(
        [FromBody] RefreshTokenRequest? request,
        CancellationToken cancellationToken)
    {
        ApplyNoStoreHeaders();

        if (request is null || string.IsNullOrWhiteSpace(request.RefreshToken))
        {
            return ProblemResult(
                StatusCodes.Status400BadRequest,
                "Bad Request",
                AuthErrorMessages.InvalidInput);
        }

        string correlationId = HttpContext.GetCorrelationId();
        OperationResult<AuthTokenPairResult> result = await _authService.RefreshAsync(
            request.RefreshToken,
            correlationId,
            cancellationToken);

        if (!result.IsSuccess || result.Value is null)
        {
            return ProblemResult(
                StatusCodes.Status401Unauthorized,
                "Unauthorized",
                AuthErrorMessages.InvalidRefreshToken);
        }

        return Ok(MapTokenResponse(result.Value));
    }

    [HttpPost("logout")]
    [Authorize]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized, ApiProblemDetailsWriter.ContentType)]
    public async Task<IActionResult> LogoutAsync(CancellationToken cancellationToken)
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

        string correlationId = HttpContext.GetCorrelationId();
        await _authService.LogoutAsync(actor.SessionId, correlationId, cancellationToken);

        // Xóa cookie xác thực nếu client đang sử dụng luồng cookie cùng origin.
        if (Request.Cookies.ContainsKey(IdentityConstants.AccessCookieName)
            || Request.Cookies.ContainsKey(IdentityConstants.RefreshCookieName))
        {
            AuthCookieService.ClearAuthCookies(Response);
        }

        return NoContent();
    }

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

    private static AuthTokenResponse MapTokenResponse(AuthTokenPairResult tokens) => new(
        tokens.AccessToken,
        tokens.RefreshToken,
        tokens.AccessTokenExpiresAtUtc,
        tokens.RefreshIdleExpiresAtUtc,
        tokens.RefreshAbsoluteExpiresAtUtc,
        tokens.User);
}
