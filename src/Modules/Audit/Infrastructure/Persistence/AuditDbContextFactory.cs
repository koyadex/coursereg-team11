using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace CourseReg.Modules.Audit.Infrastructure.Persistence;

// Design-time factory phục vụ sinh migration độc lập cho module Audit (không chứa secret hard-code).
public sealed class AuditDbContextFactory : IDesignTimeDbContextFactory<AuditDbContext>
{
    public AuditDbContext CreateDbContext(string[] args)
    {
        string connectionString = Environment.GetEnvironmentVariable("ConnectionStrings__CourseReg")
            ?? Environment.GetEnvironmentVariable("COURSEREG_DB_CONNECTION")
            ?? "Host=localhost;Port=5432;Database=coursereg;Username=postgres";

        DbContextOptionsBuilder<AuditDbContext> optionsBuilder = new();
        optionsBuilder.UseNpgsql(
            connectionString,
            npgsql => npgsql.MigrationsHistoryTable(AuditDbContext.MigrationsHistoryTableName));

        return new AuditDbContext(optionsBuilder.Options);
    }
}
