using CourseReg.Contracts.Common;
using CourseReg.Modules.Identity.Infrastructure;
using CourseReg.Web.Presentation;
using CourseReg.Web.Security;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.Extensions.Diagnostics.HealthChecks;

WebApplicationBuilder builder = WebApplication.CreateBuilder(args);

builder.Services.AddHttpContextAccessor();
builder.Services.AddSingleton<IClock, SystemClock>();
builder.Services.AddScoped<ICorrelationContext, HttpCorrelationContext>();

// Đăng ký module Identity (fail-fast nếu thiếu ConnectionStrings:Default hoặc cấu hình JWT không hợp lệ ở non-Dev).
builder.Services.AddIdentityModule(builder.Configuration, builder.Environment);

// Antiforgery bảo vệ cookie-authenticated mutations; header X-CSRF-TOKEN phục vụ JS refresh/API cookie.
builder.Services.AddAntiforgery(options =>
{
    options.HeaderName = "X-CSRF-TOKEN";
    options.Cookie.HttpOnly = true;
    options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
    options.Cookie.SameSite = SameSiteMode.Strict;
});

builder.Services.AddScoped<IdentityJwtBearerEvents>();
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer();
builder.Services.AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
    .Configure(options => options.EventsType = typeof(IdentityJwtBearerEvents));

builder.Services.AddAuthorization(AuthorizationPolicies.Configure);
builder.Services.AddLoginRateLimiting(builder.Configuration);

// Bổ sung correlationId vào mọi phản hồi RFC 9457 ProblemDetails mà không lộ thông tin nội bộ.
builder.Services.AddProblemDetails(options =>
{
    options.CustomizeProblemDetails = context =>
    {
        context.ProblemDetails.Extensions.TryAdd(
            ApiProblemDetailsWriter.CorrelationIdExtensionKey,
            context.HttpContext.GetCorrelationId());
    };
});

// Chỉ bật CORS khi cấu hình allowlist tường minh các origin cụ thể, không dùng wildcard.
const string corsPolicyName = "ConfiguredOrigins";
string[] allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];
if (allowedOrigins.Length > 0)
{
    foreach (string origin in allowedOrigins)
    {
        if (string.IsNullOrWhiteSpace(origin) || origin.Contains('*', StringComparison.Ordinal))
        {
            throw new InvalidOperationException("CORS allowed origins must be exact origins without wildcards.");
        }
    }

    builder.Services.AddCors(options =>
    {
        options.AddPolicy(corsPolicyName, policy =>
            policy.WithOrigins(allowedOrigins)
                .AllowAnyHeader()
                .AllowAnyMethod()
                .AllowCredentials());
    });
}

builder.Services.AddControllers();
builder.Services.AddCourseRegSwagger();
builder.Services.AddRazorPages();

// Endpoint liveness/readiness chỉ trả trạng thái tổng quát, không lộ PII hay thông tin nội bộ.
builder.Services.AddHealthChecks()
    .AddCheck("self", () => HealthCheckResult.Healthy(), tags: ["live"])
    .AddCheck("readiness", () => HealthCheckResult.Healthy(), tags: ["ready"]);

WebApplication app = builder.Build();

app.UseMiddleware<CorrelationIdMiddleware>();
app.UseMiddleware<SecurityHeadersMiddleware>();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler(exceptionApp =>
    {
        exceptionApp.Run(async context =>
        {
            if (context.IsApiRequest())
            {
                await ApiProblemDetailsWriter.WriteAsync(
                    context,
                    StatusCodes.Status500InternalServerError,
                    "Internal Server Error",
                    AuthErrorMessages.UnexpectedError,
                    context.RequestAborted);
                return;
            }

            context.Response.Redirect("/Error");
        });
    });
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseRouting();

if (allowedOrigins.Length > 0)
{
    app.UseCors(corsPolicyName);
}

app.UseAuthentication();
app.UseAuthorization();
app.UseMiddleware<CookieAntiforgeryMiddleware>();
app.UseMiddleware<LoginRateLimitKeyMiddleware>();
app.UseRateLimiter();

if (SwaggerSetup.IsSwaggerEnabled(app.Environment, app.Configuration))
{
    app.UseSwagger();
    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint("/swagger/v1/swagger.json", "CourseReg API v1");
        options.RoutePrefix = "swagger";
    });
}

app.MapHealthChecks("/health/live", new HealthCheckOptions
{
    Predicate = check => check.Tags.Contains("live"),
    ResponseWriter = HealthCheckResponseWriter.WriteAsync,
    AllowCachingResponses = false
});

app.MapHealthChecks("/health/ready", new HealthCheckOptions
{
    Predicate = check => check.Tags.Contains("ready"),
    ResponseWriter = HealthCheckResponseWriter.WriteAsync,
    AllowCachingResponses = false
});

app.MapStaticAssets();
app.MapControllers();
app.MapRazorPages().WithStaticAssets();

app.Run();

// Khai báo lớp partial Program để WebApplicationFactory có thể khởi tạo host trong kiểm thử tích hợp của Mảng 4.
public partial class Program;
