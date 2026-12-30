using CourseReg.Contracts.Audit;
using CourseReg.Modules.Audit.Infrastructure.Persistence;
using CourseReg.Modules.Audit.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace CourseReg.Modules.Audit.Infrastructure;

// Đăng ký DbContext, factory độc lập cho failure-audit và các service của module Audit vào composition root.
public static class AuditServiceCollectionExtensions
{
    public static IServiceCollection AddAuditModule(
        this IServiceCollection services,
        string connectionString)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentException.ThrowIfNullOrWhiteSpace(connectionString);

        void ConfigureOptions(DbContextOptionsBuilder options) =>
            options.UseNpgsql(
                connectionString,
                npgsql => npgsql.MigrationsHistoryTable(AuditDbContext.MigrationsHistoryTableName));

        services.AddDbContext<AuditDbContext>(ConfigureOptions, ServiceLifetime.Scoped);
        services.AddDbContextFactory<AuditDbContext>(ConfigureOptions, ServiceLifetime.Scoped);

        services.AddScoped<IAdminAuditWriter, AdminAuditWriter>();
        services.AddScoped<IAuditRetentionCommand, AuditRetentionCommand>();

        return services;
    }
}
