using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace CourseReg.Modules.Catalog.Infrastructure.Persistence;

// Design-time factory phục vụ sinh migration độc lập cho module Catalog (không chứa secret hard-code).
public sealed class CatalogDbContextFactory : IDesignTimeDbContextFactory<CatalogDbContext>
{
    public CatalogDbContext CreateDbContext(string[] args)
    {
        // Sinh migration không cần kết nối; lệnh cập nhật database sẽ báo lỗi rõ ràng nếu thiếu biến này thay vì trỏ nhầm về localhost.
        string? connectionString = Environment.GetEnvironmentVariable("ConnectionStrings__Default");

        DbContextOptionsBuilder<CatalogDbContext> optionsBuilder = new();
        optionsBuilder.UseNpgsql(
            connectionString,
            npgsql => npgsql.MigrationsHistoryTable(CatalogDbContext.MigrationsHistoryTableName));

        return new CatalogDbContext(optionsBuilder.Options);
    }
}
