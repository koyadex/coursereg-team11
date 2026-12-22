using System.Text.Json;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace CourseReg.Web.Presentation;

// Ghi phản hồi health/readiness tối giản, không lưu cache và không làm lộ PII, exception hay cấu hình nội bộ.
public static class HealthCheckResponseWriter
{
    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    public static async Task WriteAsync(HttpContext context, HealthReport report)
    {
        context.Response.ContentType = "application/json; charset=utf-8";
        context.Response.Headers.CacheControl = "no-store";

        var payload = new
        {
            status = report.Status.ToString()
        };

        await JsonSerializer.SerializeAsync(
            context.Response.Body,
            payload,
            SerializerOptions,
            context.RequestAborted);
    }
}
