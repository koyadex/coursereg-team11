using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace CourseReg.Modules.Identity.Infrastructure.Persistence;

// Design-time factory phục vụ sinh migration độc lập cho module Identity; không tự fallback sang localhost.
public sealed class IdentityDbContextFactory : IDesignTimeDbContextFactory<IdentityDbContext>
{
    public IdentityDbContext CreateDbContext(string[] args)
    {
        string? connectionString = Environment.GetEnvironmentVariable("ConnectionStrings__Default");

        DbContextOptionsBuilder<IdentityDbContext> optionsBuilder = new();
        optionsBuilder.UseNpgsql(
            connectionString,
            npgsql => npgsql.MigrationsHistoryTable(IdentityDbContext.MigrationsHistoryTableName));

        return new IdentityDbContext(optionsBuilder.Options);
    }
}
