using CourseReg.Modules.Identity.Domain;
using Microsoft.EntityFrameworkCore;

namespace CourseReg.Modules.Identity.Infrastructure.Persistence;

// DbContext riêng của module Identity; tách bảng lịch sử migration để không xung đột với các module khác.
public sealed class IdentityDbContext : DbContext
{
    public const string MigrationsHistoryTableName = "__ef_migrations_history_identity";

    public IdentityDbContext(DbContextOptions<IdentityDbContext> options)
        : base(options)
    {
    }

    public DbSet<UserAccount> UserAccounts => Set<UserAccount>();

    public DbSet<StudentAccount> StudentAccounts => Set<StudentAccount>();

    public DbSet<AdminAccount> AdminAccounts => Set<AdminAccount>();

    public DbSet<AuthSession> AuthSessions => Set<AuthSession>();

    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(IdentityDbContext).Assembly);
    }
}
