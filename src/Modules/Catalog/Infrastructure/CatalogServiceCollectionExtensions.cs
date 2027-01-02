using CourseReg.Contracts.Catalog;
using CourseReg.Modules.Catalog.Application;
using CourseReg.Modules.Catalog.Application.Abstractions;
using CourseReg.Modules.Catalog.Domain.Services;
using CourseReg.Modules.Catalog.Infrastructure.Persistence;
using CourseReg.Modules.Catalog.Infrastructure.Persistence.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace CourseReg.Modules.Catalog.Infrastructure;

// Đăng ký DbContext và các service Application/Infrastructure của MOD-002 Catalog vào composition root.
public static class CatalogServiceCollectionExtensions
{
    public static IServiceCollection AddCatalogModule(
        this IServiceCollection services,
        string connectionString)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentException.ThrowIfNullOrWhiteSpace(connectionString);

        services.AddDbContext<CatalogDbContext>(options =>
            options.UseNpgsql(
                connectionString,
                npgsql => npgsql.MigrationsHistoryTable(CatalogDbContext.MigrationsHistoryTableName)));

        services.AddSingleton<IPrerequisiteCycleValidator, PrerequisiteCycleValidator>();
        services.AddSingleton<ICourseScopeResolver, CourseScopeResolver>();
        services.AddSingleton<InMemoryStagedBundleStore>();

        services.AddScoped<IL2BundleSource, L2BundleReader>();
        services.AddScoped<BundleValidator>();
        services.AddScoped<ICatalogReadRepository, EfCatalogReadRepository>();
        services.AddScoped<IStagingRepository, EfStagingRepository>();
        services.AddScoped<ITermFreezeChecker, ActiveBatchTermFreezeChecker>();
        services.AddScoped<ICatalogQueryService, CatalogQueryService>();
        services.AddScoped<ICatalogImportService, CatalogActivator>();

        return services;
    }
}
