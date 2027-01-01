using CourseReg.Web.Presentation;
using Microsoft.AspNetCore.Antiforgery;

namespace CourseReg.Web.Security;

// Bắt buộc kiểm tra CSRF/antiforgery cho mọi mutation /api/** được xác thực bằng cookie; request thuần Bearer không yêu cầu CSRF.
public sealed class CookieAntiforgeryMiddleware
{
    private readonly RequestDelegate _next;

    public CookieAntiforgeryMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    public async Task InvokeAsync(HttpContext context, IAntiforgery antiforgery)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(antiforgery);

        if (context.IsApiRequest()
            && IsMutatingMethod(context.Request.Method)
            && context.GetAuthTransport() == AuthTransport.Cookie
            && context.User.Identity?.IsAuthenticated == true)
        {
            try
            {
                await antiforgery.ValidateRequestAsync(context);
            }
            catch (AntiforgeryValidationException)
            {
                await ApiProblemDetailsWriter.WriteAsync(
                    context,
                    StatusCodes.Status400BadRequest,
                    "Invalid CSRF Token",
                    AuthErrorMessages.InvalidCsrf,
                    context.RequestAborted);
                return;
            }
        }

        await _next(context);
    }

    private static bool IsMutatingMethod(string method) =>
        HttpMethods.IsPost(method)
        || HttpMethods.IsPut(method)
        || HttpMethods.IsPatch(method)
        || HttpMethods.IsDelete(method);
}
