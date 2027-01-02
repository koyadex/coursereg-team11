using CourseReg.Modules.Catalog.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace CourseReg.Modules.Catalog.Infrastructure.Persistence;

// DbContext riêng của module Catalog (12 bảng cốt lõi MOD-002 theo DOC-DESIGN-001).
public sealed class CatalogDbContext : DbContext
{
    public const string MigrationsHistoryTableName = "__ef_migrations_history_catalog";

    public CatalogDbContext(DbContextOptions<CatalogDbContext> options)
        : base(options)
    {
    }

    public DbSet<Faculty> Faculties => Set<Faculty>();

    public DbSet<Major> Majors => Set<Major>();

    public DbSet<Cohort> Cohorts => Set<Cohort>();

    public DbSet<L2ImportBatch> L2ImportBatches => Set<L2ImportBatch>();

    public DbSet<CourseIdentity> CourseIdentities => Set<CourseIdentity>();

    public DbSet<TermCourseOffering> TermCourseOfferings => Set<TermCourseOffering>();

    public DbSet<CourseScope> CourseScopes => Set<CourseScope>();

    public DbSet<CoursePrerequisite> CoursePrerequisites => Set<CoursePrerequisite>();

    public DbSet<Section> Sections => Set<Section>();

    public DbSet<SectionSchedule> SectionSchedules => Set<SectionSchedule>();

    public DbSet<PassedCourse> PassedCourses => Set<PassedCourse>();

    public DbSet<FeeRate> FeeRates => Set<FeeRate>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(CatalogDbContext).Assembly);
    }
}
