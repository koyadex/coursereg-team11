using Microsoft.OpenApi;

namespace CourseReg.Web.Security;

// Cấu hình OpenAPI/Swagger UI kèm nút Authorize JWT Bearer (chỉ bật ở Development hoặc khi cấu hình tường minh).
public static class SwaggerSetup
{
    private const string BearerSchemeName = "Bearer";

    public static IServiceCollection AddCourseRegSwagger(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        services.AddEndpointsApiExplorer();
        services.AddSwaggerGen(options =>
        {
            options.SwaggerDoc("v1", new OpenApiInfo
            {
                Title = "CourseReg API",
                Version = "v1",
                Description = "REST API for CourseReg with JWT Bearer authentication and RFC 9457 ProblemDetails."
            });

            options.AddSecurityDefinition(BearerSchemeName, new OpenApiSecurityScheme
            {
                Name = "Authorization",
                Type = SecuritySchemeType.Http,
                Scheme = "bearer",
                BearerFormat = "JWT",
                In = ParameterLocation.Header,
                Description = "Enter your RS256 access JWT. Role and scope are always verified from server-side DB state."
            });

            options.AddSecurityRequirement(document => new OpenApiSecurityRequirement
            {
                [new OpenApiSecuritySchemeReference(BearerSchemeName, document)] = []
            });
        });

        return services;
    }

    public static bool IsSwaggerEnabled(IHostEnvironment environment, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(environment);
        ArgumentNullException.ThrowIfNull(configuration);

        return environment.IsDevelopment() || configuration.GetValue<bool>("Swagger:Enabled");
    }
}
