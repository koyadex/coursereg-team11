using Microsoft.AspNetCore.Mvc;

namespace CourseReg.Web.Security;

// Ghi phản hồi lỗi chuẩn RFC 9457 ProblemDetails kèm correlationId, không lộ stack trace hay bí mật.
public static class ApiProblemDetailsWriter
{
    public const string CorrelationIdExtensionKey = "correlationId";
    public const string ContentType = "application/problem+json";

    public static Task WriteAsync(
        HttpContext context,
        int statusCode,
        string title,
        string detail,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(context);

        ProblemDetails problem = Create(context, statusCode, title, detail);
        context.Response.StatusCode = statusCode;
        return context.Response.WriteAsJsonAsync(
            problem,
            options: null,
            contentType: ContentType,
            cancellationToken: cancellationToken);
    }

    public static ProblemDetails Create(
        HttpContext context,
        int statusCode,
        string title,
        string detail)
    {
        ArgumentNullException.ThrowIfNull(context);

        ProblemDetails problem = new()
        {
            Status = statusCode,
            Title = title,
            Detail = detail,
            Instance = context.Request.Path.Value,
            Type = statusCode switch
            {
                StatusCodes.Status400BadRequest => "https://tools.ietf.org/html/rfc9110#section-15.5.1",
                StatusCodes.Status401Unauthorized => "https://tools.ietf.org/html/rfc9110#section-15.5.2",
                StatusCodes.Status403Forbidden => "https://tools.ietf.org/html/rfc9110#section-15.5.4",
                StatusCodes.Status429TooManyRequests => "https://tools.ietf.org/html/rfc6585#section-4",
                StatusCodes.Status500InternalServerError => "https://tools.ietf.org/html/rfc9110#section-15.6.1",
                StatusCodes.Status503ServiceUnavailable => "https://tools.ietf.org/html/rfc9110#section-15.6.4",
                _ => "about:blank"
            }
        };

        problem.Extensions[CorrelationIdExtensionKey] = context.GetCorrelationId();
        return problem;
    }
}
