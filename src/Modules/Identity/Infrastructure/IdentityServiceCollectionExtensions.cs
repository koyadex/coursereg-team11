using CourseReg.Contracts.Identity;
using CourseReg.Modules.Identity.Application;
using CourseReg.Modules.Identity.Domain;
using CourseReg.Modules.Identity.Infrastructure.Persistence;
using CourseReg.Modules.Identity.Infrastructure.Security;
using CourseReg.Modules.Identity.Infrastructure.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;

namespace CourseReg.Modules.Identity.Infrastructure;

// Đăng ký DbContext, Argon2id hasher, JWT RS256 service và các port công khai của module Identity vào composition root.
public static class IdentityServiceCollectionExtensions
{
    public static IServiceCollection AddIdentityModule(
        this IServiceCollection services,
        IConfiguration configuration,
        IHostEnvironment environment)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);
        ArgumentNullException.ThrowIfNull(environment);

        string? connectionString = configuration.GetConnectionString("Default");
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException(
                "Connection string 'ConnectionStrings:Default' must be configured for the Identity module.");
        }

        Argon2idOptions argon2Options = new();
        configuration.GetSection(Argon2idOptions.SectionName).Bind(argon2Options);
        argon2Options.Validate();

        JwtOptions jwtOptions = new();
        configuration.GetSection(JwtOptions.SectionName).Bind(jwtOptions);
        // Xác thực cấu hình JWT ngay khi khởi động để fail-fast ở môi trường non-Development.
        JwtTokenService.ValidateConfiguration(jwtOptions, environment);

        services.AddSingleton(Options.Create(argon2Options));
        services.AddSingleton(Options.Create(jwtOptions));
        services.TryAddSingleton(environment);

        void ConfigureDbContextOptions(DbContextOptionsBuilder options) =>
            options.UseNpgsql(
                connectionString,
                npgsql => npgsql.MigrationsHistoryTable(IdentityDbContext.MigrationsHistoryTableName));

        services.AddDbContext<IdentityDbContext>(ConfigureDbContextOptions, ServiceLifetime.Scoped);
        services.AddDbContextFactory<IdentityDbContext>(ConfigureDbContextOptions, ServiceLifetime.Scoped);

        services.AddSingleton<IPasswordHasher<UserAccount>, Argon2idPasswordHasherAdapter<UserAccount>>();
        services.AddSingleton<PasswordHashingGate>();
        services.AddSingleton<JwtTokenService>();
        services.AddSingleton<IAccessTokenValidator>(sp => sp.GetRequiredService<JwtTokenService>());
        services.AddSingleton<IConfigureOptions<JwtBearerOptions>, IdentityJwtBearerOptionsSetup>();

        services.AddScoped<IIdentityAuthService, IdentityAuthService>();
        services.AddScoped<IActorResolver, IdentityActorResolver>();
        services.AddScoped<IStudentAccessReader, StudentAccessReader>();
        services.AddScoped<IAdminStudentAccountService, AdminStudentAccountService>();

        return services;
    }

    // Áp dụng migration Identity khi khởi động dev/demo (ADR-07); production dùng bước migration có kiểm soát riêng.
    public static async Task MigrateIdentityDatabaseAsync(
        this IServiceProvider services,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(services);

        await using AsyncServiceScope scope = services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<IdentityDbContext>().Database.MigrateAsync(cancellationToken);
    }
}
