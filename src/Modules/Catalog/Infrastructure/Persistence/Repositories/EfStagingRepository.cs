using System.Collections.Concurrent;
using CourseReg.Contracts.Catalog;
using CourseReg.Modules.Catalog.Application.Abstractions;
using CourseReg.Modules.Catalog.Domain.Entities;
using CourseReg.Modules.Catalog.Domain.ValueObjects;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace CourseReg.Modules.Catalog.Infrastructure.Persistence.Repositories;

// Kho đệm trung lập giữ payload bundle giữa bước Stage và Activate (giữ nguyên 12 bảng baseline theo DOC-DESIGN-001).
internal sealed class InMemoryStagedBundleStore
{
    private readonly ConcurrentDictionary<Guid, L2BundleDto> _bundles = new();

    public void Save(Guid batchId, L2BundleDto bundle) => _bundles[batchId] = bundle;

    public L2BundleDto? Get(Guid batchId) => _bundles.GetValueOrDefault(batchId);

    public void Remove(Guid batchId) => _bundles.TryRemove(batchId, out _);
}

// Triển khai IStagingRepository trên PostgreSQL với transaction nguyên tử khi kích hoạt gói L2.
internal sealed class EfStagingRepository : IStagingRepository
{
    private readonly CatalogDbContext _dbContext;
    private readonly InMemoryStagedBundleStore _bundleStore;

    public EfStagingRepository(
        CatalogDbContext dbContext,
        InMemoryStagedBundleStore bundleStore)
    {
        ArgumentNullException.ThrowIfNull(dbContext);
        ArgumentNullException.ThrowIfNull(bundleStore);

        _dbContext = dbContext;
        _bundleStore = bundleStore;
    }

    public Task<L2ImportBatch?> GetBatchByIdAsync(Guid batchId, CancellationToken cancellationToken = default) =>
        _dbContext.L2ImportBatches.FirstOrDefaultAsync(b => b.Id == batchId, cancellationToken);

    public Task<L2ImportBatch?> GetBatchByTermAndVersionAsync(
        Guid termId,
        string sourceVersion,
        CancellationToken cancellationToken = default) =>
        _dbContext.L2ImportBatches
            .AsNoTracking()
            .FirstOrDefaultAsync(b => b.TermId == termId && b.SourceVersion == sourceVersion, cancellationToken);

    public async Task<IReadOnlyList<(Guid CourseIdentityId, Guid PrerequisiteCourseId)>> GetExistingPrerequisiteEdgesAsync(
        CancellationToken cancellationToken = default)
    {
        var rows = await _dbContext.CoursePrerequisites
            .AsNoTracking()
            .Select(p => new { p.CourseIdentityId, p.PrerequisiteCourseId })
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        return rows.Select(r => (r.CourseIdentityId, r.PrerequisiteCourseId)).ToList();
    }

    public async Task<IReadOnlyDictionary<string, Guid>> GetExistingCourseIdsByCodeAsync(CancellationToken cancellationToken = default) =>
        await _dbContext.CourseIdentities
            .AsNoTracking()
            .ToDictionaryAsync(c => c.Code, c => c.Id, StringComparer.OrdinalIgnoreCase, cancellationToken)
            .ConfigureAwait(false);

    public async Task<IReadOnlyDictionary<string, Guid>> GetExistingFacultyIdsByCodeAsync(CancellationToken cancellationToken = default) =>
        await _dbContext.Faculties
            .AsNoTracking()
            .ToDictionaryAsync(f => f.Code, f => f.Id, StringComparer.OrdinalIgnoreCase, cancellationToken)
            .ConfigureAwait(false);

    public async Task<IReadOnlyDictionary<string, Guid>> GetExistingMajorIdsByCodeAsync(CancellationToken cancellationToken = default) =>
        await _dbContext.Majors
            .AsNoTracking()
            .ToDictionaryAsync(m => m.Code, m => m.Id, StringComparer.OrdinalIgnoreCase, cancellationToken)
            .ConfigureAwait(false);

    public async Task SaveStagedBatchAsync(
        L2ImportBatch batch,
        L2BundleDto? bundle,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(batch);

        _dbContext.L2ImportBatches.Add(batch);
        await _dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

        if (bundle is not null)
        {
            _bundleStore.Save(batch.Id, bundle);
        }
    }

    public Task<L2BundleDto?> GetStagedBundleAsync(Guid batchId, CancellationToken cancellationToken = default) =>
        Task.FromResult(_bundleStore.Get(batchId));

    public async Task ActivateBatchAtomicallyAsync(
        L2ImportBatch batch,
        L2BundleDto bundle,
        DateTimeOffset activatedAtUtc,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(batch);
        ArgumentNullException.ThrowIfNull(bundle);

        await using IDbContextTransaction transaction = await _dbContext.Database
            .BeginTransactionAsync(cancellationToken)
            .ConfigureAwait(false);

        try
        {
            DateTimeOffset utcNow = activatedAtUtc.ToUniversalTime();

            Dictionary<string, Guid> facultyMap = await _dbContext.Faculties
                .AsNoTracking()
                .ToDictionaryAsync(x => x.Code, x => x.Id, StringComparer.OrdinalIgnoreCase, cancellationToken)
                .ConfigureAwait(false);

            foreach (L2FacultyRow row in bundle.Faculties)
            {
                string code = row.Code.Trim().ToUpperInvariant();
                if (facultyMap.ContainsKey(code))
                {
                    continue;
                }

                Faculty faculty = Faculty.Create(code, row.Name, utcNow, row.Id);
                _dbContext.Faculties.Add(faculty);
                facultyMap[code] = faculty.Id;
            }

            Dictionary<string, Guid> majorMap = await _dbContext.Majors
                .AsNoTracking()
                .ToDictionaryAsync(x => x.Code, x => x.Id, StringComparer.OrdinalIgnoreCase, cancellationToken)
                .ConfigureAwait(false);

            foreach (L2MajorRow row in bundle.Majors)
            {
                string code = row.Code.Trim().ToUpperInvariant();
                if (majorMap.ContainsKey(code))
                {
                    continue;
                }

                Guid facultyId = facultyMap[row.FacultyCode.Trim().ToUpperInvariant()];
                Major major = Major.Create(facultyId, code, row.Name, utcNow, row.Id);
                _dbContext.Majors.Add(major);
                majorMap[code] = major.Id;
            }

            HashSet<string> existingCohortCodes = (await _dbContext.Cohorts
                .AsNoTracking()
                .Select(x => x.Code)
                .ToListAsync(cancellationToken)
                .ConfigureAwait(false))
                .ToHashSet(StringComparer.OrdinalIgnoreCase);

            foreach (L2CohortRow row in bundle.Cohorts)
            {
                string code = row.Code.Trim().ToUpperInvariant();
                if (!existingCohortCodes.Add(code))
                {
                    continue;
                }

                _dbContext.Cohorts.Add(Cohort.Create(code, row.Name, row.EntryYear, utcNow, row.Id));
            }

            Dictionary<string, Guid> courseMap = await _dbContext.CourseIdentities
                .AsNoTracking()
                .ToDictionaryAsync(x => x.Code, x => x.Id, StringComparer.OrdinalIgnoreCase, cancellationToken)
                .ConfigureAwait(false);

            foreach (L2CourseRow row in bundle.Courses)
            {
                string code = row.Code.Trim().ToUpperInvariant();
                if (courseMap.ContainsKey(code))
                {
                    continue;
                }

                Guid facultyId = facultyMap[row.ManagingFacultyCode.Trim().ToUpperInvariant()];
                CourseIdentity course = CourseIdentity.Create(code, row.DefaultName, Credits.Create(row.DefaultCredits), facultyId, utcNow, row.Id);
                _dbContext.CourseIdentities.Add(course);
                courseMap[code] = course.Id;
            }

            HashSet<(Guid, Guid)> existingPrereqs = (await _dbContext.CoursePrerequisites
                .AsNoTracking()
                .Select(x => new { x.CourseIdentityId, x.PrerequisiteCourseId })
                .ToListAsync(cancellationToken)
                .ConfigureAwait(false))
                .Select(x => (x.CourseIdentityId, x.PrerequisiteCourseId))
                .ToHashSet();

            foreach (L2PrerequisiteRow row in bundle.Prerequisites)
            {
                Guid courseId = courseMap[row.CourseCode.Trim().ToUpperInvariant()];
                Guid prereqId = courseMap[row.PrerequisiteCourseCode.Trim().ToUpperInvariant()];
                if (existingPrereqs.Add((courseId, prereqId)))
                {
                    _dbContext.CoursePrerequisites.Add(CoursePrerequisite.Create(courseId, prereqId, utcNow));
                }
            }

            Dictionary<string, Guid> offeringMap = new(StringComparer.OrdinalIgnoreCase);
            foreach (L2OfferingRow row in bundle.Offerings)
            {
                string code = row.CourseCode.Trim().ToUpperInvariant();
                Guid courseId = courseMap[code];
                TermCourseOffering offering = TermCourseOffering.Create(
                    bundle.TermId,
                    courseId,
                    code,
                    row.CourseName,
                    Credits.Create(row.Credits),
                    utcNow,
                    batch.Id,
                    row.Id);
                _dbContext.TermCourseOfferings.Add(offering);
                offeringMap[code] = offering.Id;
            }

            foreach (L2ScopeRow row in bundle.Scopes)
            {
                Guid offeringId = offeringMap[row.CourseCode.Trim().ToUpperInvariant()];
                CourseScope scope = row.ScopeType switch
                {
                    CatalogScopeKind.University => CourseScope.CreateUniversity(offeringId),
                    CatalogScopeKind.Faculty => CourseScope.CreateFaculty(offeringId, facultyMap[row.TargetCode!.Trim().ToUpperInvariant()]),
                    CatalogScopeKind.Major => CourseScope.CreateMajor(offeringId, majorMap[row.TargetCode!.Trim().ToUpperInvariant()]),
                    _ => throw new InvalidOperationException($"Unsupported scope type: {row.ScopeType}.")
                };
                _dbContext.CourseScopes.Add(scope);
            }

            Dictionary<(string CourseCode, string SectionCode), Guid> sectionMap = [];
            foreach (L2SectionRow row in bundle.Sections)
            {
                string courseCode = row.CourseCode.Trim().ToUpperInvariant();
                string sectionCode = row.SectionCode.Trim().ToUpperInvariant();
                Guid offeringId = offeringMap[courseCode];
                Section section = Section.Create(offeringId, sectionCode, row.InstructorName, row.RoomCode, row.Capacity, utcNow, row.Id);
                _dbContext.Sections.Add(section);
                sectionMap[(courseCode, sectionCode)] = section.Id;
            }

            foreach (L2ScheduleRow row in bundle.Schedules)
            {
                string courseCode = row.CourseCode.Trim().ToUpperInvariant();
                string sectionCode = row.SectionCode.Trim().ToUpperInvariant();
                Guid sectionId = sectionMap[(courseCode, sectionCode)];
                ScheduleSlot slot = ScheduleSlot.Create(row.DayOfWeek, row.StartTime, row.EndTime);
                _dbContext.SectionSchedules.Add(SectionSchedule.Create(sectionId, slot, row.RoomCode));
            }

            HashSet<(Guid, Guid, Guid)> existingPassed = (await _dbContext.PassedCourses
                .AsNoTracking()
                .Select(x => new { x.StudentId, x.CourseIdentityId, x.TermId })
                .ToListAsync(cancellationToken)
                .ConfigureAwait(false))
                .Select(x => (x.StudentId, x.CourseIdentityId, x.TermId))
                .ToHashSet();

            foreach (L2PassedCourseRow row in bundle.PassedCourses)
            {
                Guid courseId = courseMap[row.CourseCode.Trim().ToUpperInvariant()];
                if (existingPassed.Add((row.StudentId, courseId, row.TermId)))
                {
                    _dbContext.PassedCourses.Add(PassedCourse.Create(row.StudentId, courseId, row.TermId, utcNow));
                }
            }

            HashSet<(Guid, string)> existingFeeRates = (await _dbContext.FeeRates
                .AsNoTracking()
                .Select(x => new { x.SchoolYearId, x.SourceVersion })
                .ToListAsync(cancellationToken)
                .ConfigureAwait(false))
                .Select(x => (x.SchoolYearId, x.SourceVersion.ToUpperInvariant()))
                .ToHashSet();

            foreach (L2FeeRateRow row in bundle.FeeRates)
            {
                string version = row.SourceVersion.Trim();
                if (existingFeeRates.Add((row.SchoolYearId, version.ToUpperInvariant())))
                {
                    _dbContext.FeeRates.Add(FeeRate.Create(
                        row.SchoolYearId,
                        Money.FromRoundedVnd(row.AmountPerCreditVnd),
                        version,
                        utcNow,
                        batch.Id,
                        row.Id));
                }
            }

            batch.MarkActivated(utcNow, "Validated and activated atomically.");
            await _dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
            await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
            _bundleStore.Remove(batch.Id);
        }
        catch
        {
            await transaction.RollbackAsync(cancellationToken).ConfigureAwait(false);
            throw;
        }
    }
}
