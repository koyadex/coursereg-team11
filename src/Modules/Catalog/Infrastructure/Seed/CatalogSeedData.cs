using CourseReg.Modules.Catalog.Domain.Entities;
using CourseReg.Modules.Catalog.Domain.Services;
using CourseReg.Modules.Catalog.Domain.ValueObjects;
using CourseReg.Modules.Catalog.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace CourseReg.Modules.Catalog.Infrastructure.Seed;

// Seed dữ liệu mẫu idempotent cho 12 bảng cốt lõi của module Catalog.
public static class CatalogSeedData
{
    private const string DemoBatchChecksum = "e3b0c44298fc1c149afbf4c8996fb92427ae41e4649b934ca495991b7852b855";
    private static readonly DateTimeOffset BaseCreatedUtc = new(2025, 7, 1, 0, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset PassedRecordedUtc = new(2025, 6, 30, 10, 0, 0, TimeSpan.Zero);

    public static async Task SeedAsync(CatalogDbContext dbContext, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(dbContext);

        await SeedFacultiesAsync(dbContext, cancellationToken).ConfigureAwait(false);
        await SeedMajorsAsync(dbContext, cancellationToken).ConfigureAwait(false);
        await SeedCohortsAsync(dbContext, cancellationToken).ConfigureAwait(false);
        await SeedImportBatchAsync(dbContext, cancellationToken).ConfigureAwait(false);
        await SeedFeeRatesAsync(dbContext, cancellationToken).ConfigureAwait(false);
        await SeedCourseIdentitiesAsync(dbContext, cancellationToken).ConfigureAwait(false);
        await SeedPrerequisitesAsync(dbContext, cancellationToken).ConfigureAwait(false);
        await SeedOfferingsAsync(dbContext, cancellationToken).ConfigureAwait(false);
        await SeedScopesAsync(dbContext, cancellationToken).ConfigureAwait(false);
        await SeedSectionsAndSchedulesAsync(dbContext, cancellationToken).ConfigureAwait(false);
        await SeedPassedCoursesAsync(dbContext, cancellationToken).ConfigureAwait(false);
    }

    private static async Task SeedFacultiesAsync(CatalogDbContext dbContext, CancellationToken cancellationToken)
    {
        HashSet<Guid> existing = (await dbContext.Faculties.AsNoTracking().Select(x => x.Id).ToListAsync(cancellationToken).ConfigureAwait(false)).ToHashSet();

        Faculty[] items =
        [
            Faculty.Create("CNTT", "Khoa Công nghệ Thông tin", BaseCreatedUtc, CatalogSeedIds.FacultyCntt),
            Faculty.Create("TOAN", "Khoa Toán – Tin", BaseCreatedUtc, CatalogSeedIds.FacultyToan),
            Faculty.Create("KT", "Khoa Kinh tế Số", BaseCreatedUtc, CatalogSeedIds.FacultyKt)
        ];

        List<Faculty> toAdd = items.Where(x => !existing.Contains(x.Id)).ToList();
        if (toAdd.Count > 0)
        {
            dbContext.Faculties.AddRange(toAdd);
            await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        }
    }

    private static async Task SeedMajorsAsync(CatalogDbContext dbContext, CancellationToken cancellationToken)
    {
        HashSet<Guid> existing = (await dbContext.Majors.AsNoTracking().Select(x => x.Id).ToListAsync(cancellationToken).ConfigureAwait(false)).ToHashSet();

        Major[] items =
        [
            Major.Create(CatalogSeedIds.FacultyCntt, "CNTT-KHDL", "Khoa học Dữ liệu", BaseCreatedUtc, CatalogSeedIds.MajorCnttKhdl),
            Major.Create(CatalogSeedIds.FacultyCntt, "CNTT-HTTT", "Hệ thống Thông tin", BaseCreatedUtc, CatalogSeedIds.MajorCnttHttt),
            Major.Create(CatalogSeedIds.FacultyToan, "TOAN-UD", "Toán Ứng dụng", BaseCreatedUtc, CatalogSeedIds.MajorToanUd),
            Major.Create(CatalogSeedIds.FacultyKt, "KTS-TMDT", "Thương mại Điện tử", BaseCreatedUtc, CatalogSeedIds.MajorKtsTmdt)
        ];

        List<Major> toAdd = items.Where(x => !existing.Contains(x.Id)).ToList();
        if (toAdd.Count > 0)
        {
            dbContext.Majors.AddRange(toAdd);
            await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        }
    }

    private static async Task SeedCohortsAsync(CatalogDbContext dbContext, CancellationToken cancellationToken)
    {
        HashSet<Guid> existing = (await dbContext.Cohorts.AsNoTracking().Select(x => x.Id).ToListAsync(cancellationToken).ConfigureAwait(false)).ToHashSet();

        Cohort[] items =
        [
            Cohort.Create("K23", "Khóa 2023", 2023, BaseCreatedUtc, CatalogSeedIds.CohortK23),
            Cohort.Create("K24", "Khóa 2024", 2024, BaseCreatedUtc, CatalogSeedIds.CohortK24),
            Cohort.Create("K25", "Khóa 2025", 2025, BaseCreatedUtc, CatalogSeedIds.CohortK25)
        ];

        List<Cohort> toAdd = items.Where(x => !existing.Contains(x.Id)).ToList();
        if (toAdd.Count > 0)
        {
            dbContext.Cohorts.AddRange(toAdd);
            await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        }
    }

    private static async Task SeedImportBatchAsync(CatalogDbContext dbContext, CancellationToken cancellationToken)
    {
        bool exists = await dbContext.L2ImportBatches
            .AsNoTracking()
            .AnyAsync(x => x.Id == CatalogSeedIds.ImportBatch2025Hk1, cancellationToken)
            .ConfigureAwait(false);

        if (!exists)
        {
            L2ImportBatch batch = L2ImportBatch.Create(
                CatalogSeedIds.Term20252026Hk1,
                "2025-2026-HK1-v1",
                DemoBatchChecksum,
                BaseCreatedUtc,
                "Synthetic demo dataset seeded idempotently.",
                CatalogSeedIds.ImportBatch2025Hk1);
            batch.MarkActivated(BaseCreatedUtc.AddMinutes(1), "Validated and activated.");

            dbContext.L2ImportBatches.Add(batch);
            await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        }
    }

    private static async Task SeedFeeRatesAsync(CatalogDbContext dbContext, CancellationToken cancellationToken)
    {
        HashSet<Guid> existing = (await dbContext.FeeRates.AsNoTracking().Select(x => x.Id).ToListAsync(cancellationToken).ConfigureAwait(false)).ToHashSet();

        FeeRate[] items =
        [
            FeeRate.Create(
                CatalogSeedIds.SchoolYear20242025,
                Money.FromRoundedVnd(500_000m),
                "2024-2025-v1",
                BaseCreatedUtc,
                importBatchId: null,
                id: CatalogSeedIds.FeeRate20242025),
            FeeRate.Create(
                CatalogSeedIds.SchoolYear20252026,
                Money.FromRoundedVnd(550_000m),
                "2025-2026-v1",
                BaseCreatedUtc,
                importBatchId: CatalogSeedIds.ImportBatch2025Hk1,
                id: CatalogSeedIds.FeeRate20252026)
        ];

        List<FeeRate> toAdd = items.Where(x => !existing.Contains(x.Id)).ToList();
        if (toAdd.Count > 0)
        {
            dbContext.FeeRates.AddRange(toAdd);
            await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        }
    }

    private static async Task SeedCourseIdentitiesAsync(CatalogDbContext dbContext, CancellationToken cancellationToken)
    {
        HashSet<Guid> existing = (await dbContext.CourseIdentities.AsNoTracking().Select(x => x.Id).ToListAsync(cancellationToken).ConfigureAwait(false)).ToHashSet();

        CourseIdentity[] items =
        [
            CourseIdentity.Create("CS101", "Nhập môn Lập trình", Credits.Create(3), CatalogSeedIds.FacultyCntt, BaseCreatedUtc, CatalogSeedIds.CourseCs101),
            CourseIdentity.Create("CS102", "Cấu trúc Dữ liệu và Giải thuật", Credits.Create(3), CatalogSeedIds.FacultyCntt, BaseCreatedUtc, CatalogSeedIds.CourseCs102),
            CourseIdentity.Create("CS201", "Cơ sở Dữ liệu", Credits.Create(3), CatalogSeedIds.FacultyCntt, BaseCreatedUtc, CatalogSeedIds.CourseCs201),
            CourseIdentity.Create("MA101", "Giải tích 1", Credits.Create(3), CatalogSeedIds.FacultyToan, BaseCreatedUtc, CatalogSeedIds.CourseMa101),
            CourseIdentity.Create("MA202", "Xác suất Thống kê", Credits.Create(3), CatalogSeedIds.FacultyToan, BaseCreatedUtc, CatalogSeedIds.CourseMa202),
            CourseIdentity.Create("EC101", "Nguyên lý Kinh tế Số", Credits.Create(2), CatalogSeedIds.FacultyKt, BaseCreatedUtc, CatalogSeedIds.CourseEc101)
        ];

        List<CourseIdentity> toAdd = items.Where(x => !existing.Contains(x.Id)).ToList();
        if (toAdd.Count > 0)
        {
            dbContext.CourseIdentities.AddRange(toAdd);
            await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        }
    }

    private static async Task SeedPrerequisitesAsync(CatalogDbContext dbContext, CancellationToken cancellationToken)
    {
        List<(Guid CourseIdentityId, Guid PrerequisiteCourseId)> existingPairs =
            (await dbContext.CoursePrerequisites
                .AsNoTracking()
                .Select(x => new { x.CourseIdentityId, x.PrerequisiteCourseId })
                .ToListAsync(cancellationToken)
                .ConfigureAwait(false))
            .Select(x => (x.CourseIdentityId, x.PrerequisiteCourseId))
            .ToList();

        HashSet<(Guid, Guid)> existingSet = existingPairs.ToHashSet();
        PrerequisiteCycleValidator validator = new();

        (Guid CourseId, Guid PrereqId)[] desired =
        [
            (CatalogSeedIds.CourseCs102, CatalogSeedIds.CourseCs101),
            (CatalogSeedIds.CourseCs201, CatalogSeedIds.CourseCs102),
            (CatalogSeedIds.CourseMa202, CatalogSeedIds.CourseMa101)
        ];

        List<CoursePrerequisite> toAdd = [];
        foreach ((Guid courseId, Guid prereqId) in desired)
        {
            if (existingSet.Contains((courseId, prereqId)))
            {
                continue;
            }

            validator.ValidateCanAdd(courseId, prereqId, existingPairs);
            existingPairs.Add((courseId, prereqId));
            existingSet.Add((courseId, prereqId));
            toAdd.Add(CoursePrerequisite.Create(courseId, prereqId, BaseCreatedUtc));
        }

        if (toAdd.Count > 0)
        {
            dbContext.CoursePrerequisites.AddRange(toAdd);
            await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        }
    }

    private static async Task SeedOfferingsAsync(CatalogDbContext dbContext, CancellationToken cancellationToken)
    {
        HashSet<Guid> existing = (await dbContext.TermCourseOfferings.AsNoTracking().Select(x => x.Id).ToListAsync(cancellationToken).ConfigureAwait(false)).ToHashSet();

        TermCourseOffering[] items =
        [
            TermCourseOffering.Create(CatalogSeedIds.Term20252026Hk1, CatalogSeedIds.CourseCs101, "CS101", "Nhập môn Lập trình", Credits.Create(3), BaseCreatedUtc, CatalogSeedIds.ImportBatch2025Hk1, CatalogSeedIds.OfferingCs101),
            TermCourseOffering.Create(CatalogSeedIds.Term20252026Hk1, CatalogSeedIds.CourseCs102, "CS102", "Cấu trúc Dữ liệu và Giải thuật", Credits.Create(3), BaseCreatedUtc, CatalogSeedIds.ImportBatch2025Hk1, CatalogSeedIds.OfferingCs102),
            TermCourseOffering.Create(CatalogSeedIds.Term20252026Hk1, CatalogSeedIds.CourseCs201, "CS201", "Cơ sở Dữ liệu", Credits.Create(3), BaseCreatedUtc, CatalogSeedIds.ImportBatch2025Hk1, CatalogSeedIds.OfferingCs201),
            TermCourseOffering.Create(CatalogSeedIds.Term20252026Hk1, CatalogSeedIds.CourseMa101, "MA101", "Giải tích 1", Credits.Create(3), BaseCreatedUtc, CatalogSeedIds.ImportBatch2025Hk1, CatalogSeedIds.OfferingMa101),
            TermCourseOffering.Create(CatalogSeedIds.Term20252026Hk1, CatalogSeedIds.CourseMa202, "MA202", "Xác suất Thống kê", Credits.Create(3), BaseCreatedUtc, CatalogSeedIds.ImportBatch2025Hk1, CatalogSeedIds.OfferingMa202),
            TermCourseOffering.Create(CatalogSeedIds.Term20252026Hk1, CatalogSeedIds.CourseEc101, "EC101", "Nguyên lý Kinh tế Số", Credits.Create(2), BaseCreatedUtc, CatalogSeedIds.ImportBatch2025Hk1, CatalogSeedIds.OfferingEc101)
        ];

        List<TermCourseOffering> toAdd = items.Where(x => !existing.Contains(x.Id)).ToList();
        if (toAdd.Count > 0)
        {
            dbContext.TermCourseOfferings.AddRange(toAdd);
            await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        }
    }

    private static async Task SeedScopesAsync(CatalogDbContext dbContext, CancellationToken cancellationToken)
    {
        HashSet<(Guid, CourseScopeType, Guid?)> existing =
            (await dbContext.CourseScopes
                .AsNoTracking()
                .Select(x => new { x.TermCourseOfferingId, x.ScopeType, x.ScopeId })
                .ToListAsync(cancellationToken)
                .ConfigureAwait(false))
            .Select(x => (x.TermCourseOfferingId, x.ScopeType, x.ScopeId))
            .ToHashSet();

        CourseScope[] items =
        [
            CourseScope.CreateUniversity(CatalogSeedIds.OfferingCs101),
            CourseScope.CreateFaculty(CatalogSeedIds.OfferingCs102, CatalogSeedIds.FacultyCntt),
            CourseScope.CreateFaculty(CatalogSeedIds.OfferingCs201, CatalogSeedIds.FacultyCntt),
            CourseScope.CreateUniversity(CatalogSeedIds.OfferingMa101),
            CourseScope.CreateFaculty(CatalogSeedIds.OfferingMa202, CatalogSeedIds.FacultyToan),
            CourseScope.CreateFaculty(CatalogSeedIds.OfferingMa202, CatalogSeedIds.FacultyCntt),
            CourseScope.CreateMajor(CatalogSeedIds.OfferingEc101, CatalogSeedIds.MajorKtsTmdt)
        ];

        List<CourseScope> toAdd = items
            .Where(x => !existing.Contains((x.TermCourseOfferingId, x.ScopeType, x.ScopeId)))
            .ToList();

        if (toAdd.Count > 0)
        {
            dbContext.CourseScopes.AddRange(toAdd);
            await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        }
    }

    private static async Task SeedSectionsAndSchedulesAsync(CatalogDbContext dbContext, CancellationToken cancellationToken)
    {
        HashSet<Guid> existingSections = (await dbContext.Sections.AsNoTracking().Select(x => x.Id).ToListAsync(cancellationToken).ConfigureAwait(false)).ToHashSet();

        Section[] sections =
        [
            Section.Create(CatalogSeedIds.OfferingCs101, "01", "TS. Nguyễn Hoàng Minh", "A-201", 40, BaseCreatedUtc, CatalogSeedIds.SectionCs10101),
            Section.Create(CatalogSeedIds.OfferingCs101, "02", "ThS. Trần Thu Hà", "A-202", 35, BaseCreatedUtc, CatalogSeedIds.SectionCs10102),
            Section.Create(CatalogSeedIds.OfferingCs102, "01", "PGS.TS. Lê Văn Hùng", "B-101", 35, BaseCreatedUtc, CatalogSeedIds.SectionCs10201),
            Section.Create(CatalogSeedIds.OfferingCs102, "02", "ThS. Phạm Đức Anh", "B-102", 30, BaseCreatedUtc, CatalogSeedIds.SectionCs10202),
            Section.Create(CatalogSeedIds.OfferingCs201, "01", "TS. Vũ Lan Phương", "B-203", 30, BaseCreatedUtc, CatalogSeedIds.SectionCs20101),
            Section.Create(CatalogSeedIds.OfferingMa101, "01", "TS. Đỗ Quang Trung", "C-105", 45, BaseCreatedUtc, CatalogSeedIds.SectionMa10101),
            Section.Create(CatalogSeedIds.OfferingMa202, "01", "ThS. Ngô Bảo Trâm", "C-204", 35, BaseCreatedUtc, CatalogSeedIds.SectionMa20201),
            Section.Create(CatalogSeedIds.OfferingEc101, "01", "TS. Hoàng Mai Chi", "D-301", 40, BaseCreatedUtc, CatalogSeedIds.SectionEc10101)
        ];

        List<Section> sectionsToAdd = sections.Where(x => !existingSections.Contains(x.Id)).ToList();
        if (sectionsToAdd.Count > 0)
        {
            dbContext.Sections.AddRange(sectionsToAdd);
            await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        }

        HashSet<Guid> sectionsWithSchedules = (await dbContext.SectionSchedules
            .AsNoTracking()
            .Select(x => x.SectionId)
            .Distinct()
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false)).ToHashSet();

        List<SectionSchedule> schedulesToAdd = [];
        void AddSlots(Guid sectionId, params (DayOfWeek Day, TimeOnly Start, TimeOnly End, string? Room)[] slots)
        {
            if (sectionsWithSchedules.Contains(sectionId))
            {
                return;
            }

            foreach ((DayOfWeek day, TimeOnly start, TimeOnly end, string? room) in slots)
            {
                schedulesToAdd.Add(SectionSchedule.Create(sectionId, ScheduleSlot.Create(day, start, end), room));
            }
        }

        AddSlots(CatalogSeedIds.SectionCs10101,
            (DayOfWeek.Monday, new TimeOnly(7, 30), new TimeOnly(9, 30), "A-201"),
            (DayOfWeek.Thursday, new TimeOnly(9, 30), new TimeOnly(11, 30), "LAB-01"));

        AddSlots(CatalogSeedIds.SectionCs10102,
            (DayOfWeek.Tuesday, new TimeOnly(13, 0), new TimeOnly(15, 0), "A-202"),
            (DayOfWeek.Friday, new TimeOnly(13, 0), new TimeOnly(15, 0), "LAB-02"));

        AddSlots(CatalogSeedIds.SectionCs10201,
            (DayOfWeek.Monday, new TimeOnly(9, 30), new TimeOnly(11, 30), "B-101")); // Chạm biên với CS101-01 (hợp lệ)

        AddSlots(CatalogSeedIds.SectionCs10202,
            (DayOfWeek.Wednesday, new TimeOnly(7, 30), new TimeOnly(9, 30), "B-102"));

        AddSlots(CatalogSeedIds.SectionCs20101,
            (DayOfWeek.Monday, new TimeOnly(8, 0), new TimeOnly(10, 0), "B-203"), // Giao giờ với CS101-01 (test conflict)
            (DayOfWeek.Thursday, new TimeOnly(13, 30), new TimeOnly(15, 30), "LAB-03"));

        AddSlots(CatalogSeedIds.SectionMa10101,
            (DayOfWeek.Tuesday, new TimeOnly(7, 30), new TimeOnly(10, 0), "C-105"));

        AddSlots(CatalogSeedIds.SectionMa20201,
            (DayOfWeek.Wednesday, new TimeOnly(13, 30), new TimeOnly(16, 0), "C-204"));

        AddSlots(CatalogSeedIds.SectionEc10101,
            (DayOfWeek.Friday, new TimeOnly(7, 30), new TimeOnly(9, 10), "D-301"));

        if (schedulesToAdd.Count > 0)
        {
            dbContext.SectionSchedules.AddRange(schedulesToAdd);
            await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        }
    }

    private static async Task SeedPassedCoursesAsync(CatalogDbContext dbContext, CancellationToken cancellationToken)
    {
        HashSet<(Guid, Guid, Guid)> existing =
            (await dbContext.PassedCourses
                .AsNoTracking()
                .Select(x => new { x.StudentId, x.CourseIdentityId, x.TermId })
                .ToListAsync(cancellationToken)
                .ConfigureAwait(false))
            .Select(x => (x.StudentId, x.CourseIdentityId, x.TermId))
            .ToHashSet();

        (Guid StudentId, Guid CourseId)[] passedIn2024Hk2 =
        [
            (CatalogSeedIds.Student01, CatalogSeedIds.CourseCs101),
            (CatalogSeedIds.Student01, CatalogSeedIds.CourseCs102),
            (CatalogSeedIds.Student01, CatalogSeedIds.CourseMa101),
            (CatalogSeedIds.Student02, CatalogSeedIds.CourseCs101),
            (CatalogSeedIds.Student03, CatalogSeedIds.CourseCs101),
            (CatalogSeedIds.Student05, CatalogSeedIds.CourseCs101),
            (CatalogSeedIds.Student05, CatalogSeedIds.CourseCs102),
            (CatalogSeedIds.Student07, CatalogSeedIds.CourseMa101),
            (CatalogSeedIds.Student08, CatalogSeedIds.CourseMa101)
        ];

        List<PassedCourse> toAdd = passedIn2024Hk2
            .Where(pair => !existing.Contains((pair.StudentId, pair.CourseId, CatalogSeedIds.Term20242025Hk2)))
            .Select(pair => PassedCourse.Create(pair.StudentId, pair.CourseId, CatalogSeedIds.Term20242025Hk2, PassedRecordedUtc))
            .ToList();

        if (toAdd.Count > 0)
        {
            dbContext.PassedCourses.AddRange(toAdd);
            await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        }
    }
}
