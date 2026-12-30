using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace CourseReg.Modules.Audit.Infrastructure.Persistence;

// Design-time factory phục vụ sinh migration độc lập cho module Audit (không chứa secret hard-code).
public sealed class AuditDbContextFactory : IDesignTimeDbContextFactory<AuditDbContext>
{
    public AuditDbContext CreateDbContext(string[] args)
    {
        // Sinh migration không cần kết nối; lệnh cập nhật database sẽ báo lỗi rõ ràng nếu thiếu biến này thay vì trỏ nhầm về localhost.
        string? connectionString = Environment.GetEnvironmentVariable("ConnectionStrings__Default");

        DbContextOptionsBuilder<AuditDbContext> optionsBuilder = new();
        optionsBuilder.UseNpgsql(
            connectionString,
            npgsql => npgsql.MigrationsHistoryTable(AuditDbContext.MigrationsHistoryTableName));

        return new AuditDbContext(optionsBuilder.Options);
    }
}
