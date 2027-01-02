using System.Security.Claims;
using CourseReg.Contracts.Common;
using CourseReg.Contracts.Identity;
using CourseReg.Web.Presentation;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Diagnostics;

namespace CourseReg.Web.Security;

// Xử lý xác thực JWT kép (Bearer header / cr_access cookie) và đối chiếu quyền/phiên trực tiếp với DB theo ADR-05.
public sealed class IdentityJwtBearerEvents : JwtBearerEvents
{
    private const string BearerPrefix = "Bearer ";

    public override Task MessageReceived(MessageReceivedContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        // Trang /Error được re-execute sau lỗi (có thể do DB ngừng hoạt động) nên không xác thực lại để tránh lỗi lặp.
        if (context.HttpContext.Features.Get<IExceptionHandlerFeature>() is not null)
        {
            context.NoResult();
            return Task.CompletedTask;
        }

        string? authorizationHeader = context.Request.Headers.Authorization.FirstOrDefault();
        if (!string.IsNullOrWhiteSpace(authorizationHeader))
        {
            if (authorizationHeader.StartsWith(BearerPrefix, StringComparison.OrdinalIgnoreCase))
            {
                string bearerToken = authorizationHeader[BearerPrefix.Length..].Trim();
                context.HttpContext.SetAuthTransport(AuthTransport.Bearer);
                context.Token = bearerToken;
                return Task.CompletedTask;
            }

            // Nếu request gửi Authorization header không phải Bearer thì không âm thầm fallback sang cookie.
            context.HttpContext.SetAuthTransport(AuthTransport.None);
            context.NoResult();
            return Task.CompletedTask;
        }

        if (context.Request.Cookies.TryGetValue(IdentityConstants.AccessCookieName, out string? cookieToken)
            && !string.IsNullOrWhiteSpace(cookieToken))
        {
            context.HttpContext.SetAuthTransport(AuthTransport.Cookie);
            context.Token = cookieToken.Trim();
            return Task.CompletedTask;
        }

        context.HttpContext.SetAuthTransport(AuthTransport.None);
        return Task.CompletedTask;
    }

    public override async Task TokenValidated(TokenValidatedContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        ClaimsPrincipal? principal = context.Principal;
        string? subValue = principal?.FindFirst(IdentityConstants.SubjectClaimType)?.Value;
        string? sidValue = principal?.FindFirst(IdentityConstants.SessionIdClaimType)?.Value;

        if (!Guid.TryParse(subValue, out Guid userId) || userId == Guid.Empty
            || !Guid.TryParse(sidValue, out Guid sessionId) || sessionId == Guid.Empty)
        {
            context.Fail("Invalid JWT subject or session claim.");
            return;
        }

        IActorResolver actorResolver = context.HttpContext.RequestServices.GetRequiredService<IActorResolver>();
        string correlationId = context.HttpContext.GetCorrelationId();

        // Luôn xác minh session/account/role/scope hiện hành từ DB; không bao giờ tin claim role/scope trong JWT.
        OperationResult<ActorContext> result = await actorResolver.GetCurrentActorAsync(
            userId,
            sessionId,
            correlationId,
            context.HttpContext.RequestAborted);

        if (!result.IsSuccess || result.Value is null)
        {
            context.Fail("Session or account is no longer active.");
            return;
        }

        ActorContext actor = result.Value;
        List<Claim> claims =
        [
            new(IdentityConstants.SubjectClaimType, actor.UserId.ToString("D")),
            new(IdentityConstants.SessionIdClaimType, actor.SessionId.ToString("D")),
            new(ClaimTypes.Role, actor.Role.ToString())
        ];

        if (actor.FacultyId.HasValue)
        {
            claims.Add(new Claim(AuthHttpContextExtensions.FacultyIdClaimType, actor.FacultyId.Value.ToString("D")));
        }

        ClaimsIdentity verifiedIdentity = new(
            claims,
            JwtBearerDefaults.AuthenticationScheme,
            nameType: IdentityConstants.SubjectClaimType,
            roleType: ClaimTypes.Role);

        context.Principal = new ClaimsPrincipal(verifiedIdentity);
        context.HttpContext.SetActorContext(actor);
        context.HttpContext.SetAccessTokenExpiry(new DateTimeOffset(context.SecurityToken.ValidTo, TimeSpan.Zero));
    }

    public override async Task Challenge(JwtBearerChallengeContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        if (context.HttpContext.IsApiRequest())
        {
            context.HandleResponse();
            context.Response.Headers.WWWAuthenticate = "Bearer";
            await ApiProblemDetailsWriter.WriteAsync(
                context.HttpContext,
                StatusCodes.Status401Unauthorized,
                "Unauthorized",
                AuthErrorMessages.SessionInvalid,
                context.HttpContext.RequestAborted);
            return;
        }

        // Với Razor Pages, chuyển qua /auth/refresh: còn cr_refresh thì khôi phục phiên, không thì trang đó chuyển tiếp về đăng nhập.
        context.HandleResponse();
        string returnUrl = $"{context.Request.Path}{context.Request.QueryString}";
        string redirectUrl = string.IsNullOrWhiteSpace(returnUrl) || returnUrl == "/"
            ? IdentityConstants.RefreshCookiePath
            : $"{IdentityConstants.RefreshCookiePath}?returnUrl={Uri.EscapeDataString(returnUrl)}";

        context.Response.Redirect(redirectUrl);
    }

    public override async Task Forbidden(ForbiddenContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        if (context.HttpContext.IsApiRequest())
        {
            await ApiProblemDetailsWriter.WriteAsync(
                context.HttpContext,
                StatusCodes.Status403Forbidden,
                "Forbidden",
                AuthErrorMessages.Forbidden,
                context.HttpContext.RequestAborted);
            return;
        }

        context.Response.StatusCode = StatusCodes.Status403Forbidden;
        context.Response.ContentType = "text/plain; charset=utf-8";
        await context.Response.WriteAsync(AuthErrorMessages.Forbidden, context.HttpContext.RequestAborted);
    }
}
