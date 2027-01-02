using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace CourseReg.Modules.Catalog.Infrastructure.Persistence;

// Design-time factory phục vụ sinh migration độc lập cho module Catalog (không chứa secret hard-code).
public sealed class CatalogDbContextFactory : IDesignTimeDbContextFactory<CatalogDbContext>
{
    public CatalogDbContext CreateDbContext(string[] args)
    {
        string connectionString = Environment.GetEnvironmentVariable("ConnectionStrings__CourseReg")
            ?? Environment.GetEnvironmentVariable("COURSEREG_DB_CONNECTION")
            ?? "Host=localhost;Port=5432;Database=coursereg;Username=postgres";

        DbContextOptionsBuilder<CatalogDbContext> optionsBuilder = new();
        optionsBuilder.UseNpgsql(
            connectionString,
            npgsql => npgsql.MigrationsHistoryTable("__ef_migrations_history_catalog"));

        return new CatalogDbContext(optionsBuilder.Options);
    }
}
