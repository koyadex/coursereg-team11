using CourseReg.Contracts.Common;
using CourseReg.Modules.Audit.Infrastructure;
using CourseReg.Modules.Audit.Infrastructure.Persistence;
using CourseReg.Modules.Identity.Infrastructure;
using CourseReg.Web.Pages.Identity;
using CourseReg.Web.Persistence;
using CourseReg.Web.Presentation;
using CourseReg.Web.Security;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Diagnostics.HealthChecks;

WebApplicationBuilder builder = WebApplication.CreateBuilder(args);

builder.Services.AddHttpContextAccessor();
builder.Services.AddSingleton<IClock, SystemClock>();
builder.Services.AddScoped<ICorrelationContext, HttpCorrelationContext>();

// Fail-fast sớm nếu thiếu chuỗi kết nối chuẩn để không fallback ngầm về localhost.
string? defaultConnectionString = builder.Configuration.GetConnectionString("Default");
if (string.IsNullOrWhiteSpace(defaultConnectionString))
{
    throw new InvalidOperationException(
        "Connection string 'ConnectionStrings:Default' must be configured.");
}

// Cầu nối giao dịch dùng chung giữa các module trong cùng HTTP request scope.
builder.Services.AddScoped(_ => new NpgsqlTransactionScope(defaultConnectionString));
builder.Services.AddScoped<ITransactionScope>(sp => sp.GetRequiredService<NpgsqlTransactionScope>());
builder.Services.AddScoped<IDbTransactionAccessor>(sp => sp.GetRequiredService<NpgsqlTransactionScope>());

// Đăng ký module Identity và Audit (fail-fast nếu thiếu cấu hình bắt buộc).
builder.Services.AddIdentityModule(builder.Configuration, builder.Environment);
builder.Services.AddAuditModule(defaultConnectionString);

// Antiforgery bảo vệ cookie-authenticated mutations; header X-CSRF-TOKEN phục vụ JS refresh/API cookie.
builder.Services.AddAntiforgery(options =>
{
    options.HeaderName = "X-CSRF-TOKEN";
    options.Cookie.HttpOnly = true;
    // Compose dev/demo chạy HTTP; mọi môi trường khác bắt buộc HTTPS.
    options.Cookie.SecurePolicy = builder.Environment.IsDevelopment()
        ? CookieSecurePolicy.SameAsRequest
        : CookieSecurePolicy.Always;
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
builder.Services.AddRazorPages(options =>
    options.Conventions.AddPageRoute("/Identity/Logout", LogoutModel.RefreshScopedRoute));

// Endpoint liveness/readiness chỉ trả trạng thái tổng quát, không lộ PII hay thông tin nội bộ.
builder.Services.AddHealthChecks()
    .AddCheck("self", () => HealthCheckResult.Healthy(), tags: ["live"])
    .AddCheck("readiness", () => HealthCheckResult.Healthy(), tags: ["ready"]);

WebApplication app = builder.Build();

if (app.Configuration.GetValue<bool>("Database:MigrateOnStartup"))
{
    await app.Services.MigrateIdentityDatabaseAsync();

    // Dùng AsyncServiceScope riêng để áp dụng migration Audit ngay sau Identity khi chạy dev/demo.
    await using AsyncServiceScope auditScope = app.Services.CreateAsyncScope();
    await auditScope.ServiceProvider.GetRequiredService<AuditDbContext>().Database.MigrateAsync();
}

// Đặt đầu pipeline để IP client và scheme HTTPS đúng cho rate limit, cookie và HTTPS redirect khi chạy sau reverse proxy.
if (ForwardedHeadersSetup.Create(app.Configuration) is ForwardedHeadersOptions forwardedHeaders)
{
    app.UseForwardedHeaders(forwardedHeaders);
}

app.UseMiddleware<CorrelationIdMiddleware>();
app.UseMiddleware<SecurityHeadersMiddleware>();

if (!app.Environment.IsDevelopment())
{
    // Re-execute /Error tại chỗ với mã 500; scope mới để không dùng lại kết quả xác thực đã lỗi.
    app.UseExceptionHandler(new ExceptionHandlerOptions
    {
        ExceptionHandlingPath = "/Error",
        CreateScopeForErrors = true
    });

    // Lỗi của /api/** được xử lý ở nhánh trong và trả ProblemDetails.
    app.UseWhen(context => context.IsApiRequest(), apiApp =>
        apiApp.UseExceptionHandler(exceptionApp =>
            exceptionApp.Run(context => ApiProblemDetailsWriter.WriteAsync(
                context,
                StatusCodes.Status500InternalServerError,
                "Internal Server Error",
                AuthErrorMessages.UnexpectedError,
                context.RequestAborted))));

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
app.UseMiddleware<RefreshSessionMiddleware>();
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
