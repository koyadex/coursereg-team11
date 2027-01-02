using CourseReg.Contracts.Catalog;
using CourseReg.Modules.Catalog.Application.Abstractions;
using CourseReg.Modules.Catalog.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace CourseReg.Modules.Catalog.Infrastructure.Persistence.Repositories;

// Triển khai read-only ICatalogReadRepository trên PostgreSQL; luôn dùng AsNoTracking và projection để tránh N+1.
internal sealed class EfCatalogReadRepository : ICatalogReadRepository
{
    private readonly CatalogDbContext _dbContext;

    public EfCatalogReadRepository(CatalogDbContext dbContext)
    {
        ArgumentNullException.ThrowIfNull(dbContext);
        _dbContext = dbContext;
    }

    public async Task<SectionListDto> ListSectionsAsync(
        SectionListCriteria criteria,
        Guid? studentFacultyId,
        Guid? studentMajorId,
        CancellationToken cancellationToken = default)
    {
        IQueryable<Section> query = _dbContext.Sections
            .AsNoTracking()
            .Where(s => s.TermCourseOffering!.TermId == criteria.TermId);

        if (!string.IsNullOrWhiteSpace(criteria.SearchTerm))
        {
            string escaped = criteria.SearchTerm.Trim()
                .Replace(@"\", @"\\", StringComparison.Ordinal)
                .Replace("%", @"\%", StringComparison.Ordinal)
                .Replace("_", @"\_", StringComparison.Ordinal);
            string likePattern = $"%{escaped}%";
            query = query.Where(s =>
                EF.Functions.ILike(s.TermCourseOffering!.CourseCode, likePattern, @"\") ||
                EF.Functions.ILike(s.TermCourseOffering.CourseName, likePattern, @"\"));
        }

        if (criteria.FacultyId is { } filterFacultyId && filterFacultyId != Guid.Empty)
        {
            query = query.Where(s =>
                s.TermCourseOffering!.CourseIdentity!.ManagingFacultyId == filterFacultyId ||
                s.TermCourseOffering.Scopes.Any(sc =>
                    sc.ScopeType == CourseScopeType.Faculty && sc.ScopeId == filterFacultyId));
        }

        if (criteria.MajorId is { } filterMajorId && filterMajorId != Guid.Empty)
        {
            query = query.Where(s =>
                s.TermCourseOffering!.Scopes.Any(sc =>
                    sc.ScopeType == CourseScopeType.Major && sc.ScopeId == filterMajorId));
        }

        // Nếu lọc theo ngữ cảnh Sinh viên, áp dụng quy tắc union phạm vi ngay ở query server-side (mặc định từ chối).
        if (studentFacultyId.HasValue || studentMajorId.HasValue)
        {
            Guid? validFacultyId = studentFacultyId is { } fid && fid != Guid.Empty ? fid : null;
            Guid? validMajorId = studentMajorId is { } mid && mid != Guid.Empty ? mid : null;

            query = query.Where(s => s.TermCourseOffering!.Scopes.Any(sc =>
                sc.ScopeType == CourseScopeType.University ||
                (validFacultyId.HasValue && sc.ScopeType == CourseScopeType.Faculty && sc.ScopeId == validFacultyId.Value) ||
                (validMajorId.HasValue && sc.ScopeType == CourseScopeType.Major && sc.ScopeId == validMajorId.Value)));
        }

        int totalCount = await query.CountAsync(cancellationToken).ConfigureAwait(false);
        int skip = (criteria.Page - 1) * criteria.PageSize;

        var rows = await query
            .OrderBy(s => s.TermCourseOffering!.CourseCode)
            .ThenBy(s => s.Code)
            .Skip(skip)
            .Take(criteria.PageSize)
            .Select(s => new
            {
                s.Id,
                s.TermCourseOffering!.TermId,
                s.TermCourseOfferingId,
                s.TermCourseOffering.CourseIdentityId,
                s.TermCourseOffering.CourseCode,
                s.TermCourseOffering.CourseName,
                SectionCode = s.Code,
                s.TermCourseOffering.Credits,
                s.InstructorName,
                s.RoomCode,
                s.Capacity,
                Scopes = s.TermCourseOffering.Scopes
                    .Select(sc => new CourseScopeDto((CatalogScopeKind)sc.ScopeType, sc.ScopeId))
                    .ToList(),
                Schedules = s.Schedules
                    .OrderBy(sh => sh.DayOfWeek)
                    .ThenBy(sh => sh.StartTime)
                    .Select(sh => new ScheduleSlotDto(sh.DayOfWeek, sh.StartTime, sh.EndTime, sh.RoomCode))
                    .ToList()
            })
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        List<SectionListItemDto> items = rows
            .Select(r => new SectionListItemDto(
                r.Id,
                r.TermId,
                r.TermCourseOfferingId,
                r.CourseIdentityId,
                r.CourseCode,
                r.CourseName,
                r.SectionCode,
                r.Credits.Value,
                r.InstructorName,
                r.RoomCode,
                r.Capacity,
                r.Scopes,
                r.Schedules))
            .ToList();

        return new SectionListDto(items, totalCount, criteria.Page, criteria.PageSize);
    }

    public async Task<SectionDetailsDto?> GetSectionDetailsAsync(
        Guid sectionId,
        CancellationToken cancellationToken = default)
    {
        var row = await _dbContext.Sections
            .AsNoTracking()
            .Where(s => s.Id == sectionId)
            .Select(s => new
            {
                s.Id,
                s.TermCourseOffering!.TermId,
                s.TermCourseOfferingId,
                s.TermCourseOffering.CourseIdentityId,
                s.TermCourseOffering.CourseCode,
                s.TermCourseOffering.CourseName,
                SectionCode = s.Code,
                s.TermCourseOffering.Credits,
                s.InstructorName,
                s.RoomCode,
                s.Capacity,
                Scopes = s.TermCourseOffering.Scopes
                    .Select(sc => new CourseScopeDto((CatalogScopeKind)sc.ScopeType, sc.ScopeId))
                    .ToList(),
                Schedules = s.Schedules
                    .OrderBy(sh => sh.DayOfWeek)
                    .ThenBy(sh => sh.StartTime)
                    .Select(sh => new ScheduleSlotDto(sh.DayOfWeek, sh.StartTime, sh.EndTime, sh.RoomCode))
                    .ToList()
            })
            .FirstOrDefaultAsync(cancellationToken)
            .ConfigureAwait(false);

        if (row is null)
        {
            return null;
        }

        IReadOnlyList<Guid> prerequisiteIds = await GetPrerequisiteCourseIdsAsync(
            row.CourseIdentityId,
            cancellationToken)
            .ConfigureAwait(false);

        return new SectionDetailsDto(
            row.Id,
            row.TermId,
            row.TermCourseOfferingId,
            row.CourseIdentityId,
            row.CourseCode,
            row.CourseName,
            row.SectionCode,
            row.Credits.Value,
            row.InstructorName,
            row.RoomCode,
            row.Capacity,
            row.Scopes,
            row.Schedules,
            prerequisiteIds);
    }

    public async Task<OfferingFactsModel?> GetOfferingFactsAsync(
        Guid termId,
        Guid courseIdentityId,
        CancellationToken cancellationToken = default)
    {
        var row = await _dbContext.TermCourseOfferings
            .AsNoTracking()
            .Where(o => o.TermId == termId && o.CourseIdentityId == courseIdentityId)
            .Select(o => new
            {
                o.Id,
                o.TermId,
                o.CourseIdentityId,
                o.CourseName,
                o.Credits,
                Scopes = o.Scopes
                    .Select(sc => new CourseScopeDto((CatalogScopeKind)sc.ScopeType, sc.ScopeId))
                    .ToList()
            })
            .FirstOrDefaultAsync(cancellationToken)
            .ConfigureAwait(false);

        return row is null
            ? null
            : new OfferingFactsModel(row.Id, row.TermId, row.CourseIdentityId, row.CourseName, row.Credits.Value, row.Scopes);
    }

    public async Task<IReadOnlyList<Guid>> GetPrerequisiteCourseIdsAsync(
        Guid courseIdentityId,
        CancellationToken cancellationToken = default)
    {
        return await _dbContext.CoursePrerequisites
            .AsNoTracking()
            .Where(p => p.CourseIdentityId == courseIdentityId)
            .Select(p => p.PrerequisiteCourseId)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);
    }

    public async Task<IReadOnlyList<Guid>> GetPassedCourseIdsBeforeTermAsync(
        Guid studentId,
        Guid currentTermId,
        IReadOnlyCollection<Guid> requiredCourseIds,
        CancellationToken cancellationToken = default)
    {
        if (requiredCourseIds.Count == 0)
        {
            return [];
        }

        // Chỉ tính các học phần đã Đạt ở học kỳ khác/trước kỳ hiện hành (REQ-PREREQ-01).
        return await _dbContext.PassedCourses
            .AsNoTracking()
            .Where(p =>
                p.StudentId == studentId &&
                p.TermId != currentTermId &&
                requiredCourseIds.Contains(p.CourseIdentityId))
            .Select(p => p.CourseIdentityId)
            .Distinct()
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);
    }

    public async Task<FeeInputDto?> GetLatestFeeRateAsync(
        Guid schoolYearId,
        CancellationToken cancellationToken = default)
    {
        var row = await _dbContext.FeeRates
            .AsNoTracking()
            .Where(f => f.SchoolYearId == schoolYearId)
            .OrderByDescending(f => f.CreatedAtUtc)
            .Select(f => new { f.SchoolYearId, f.AmountPerCredit, f.SourceVersion })
            .FirstOrDefaultAsync(cancellationToken)
            .ConfigureAwait(false);

        return row is null
            ? null
            : new FeeInputDto(row.SchoolYearId, row.AmountPerCredit.AmountVnd, row.SourceVersion);
    }

    public Task<bool> HasActiveBatchForTermAsync(Guid termId, CancellationToken cancellationToken = default) =>
        _dbContext.L2ImportBatches
            .AsNoTracking()
            .AnyAsync(b => b.TermId == termId && b.Status == ImportBatchStatus.Active, cancellationToken);

    public Task<bool> HasOfferingsForTermAsync(Guid termId, CancellationToken cancellationToken = default) =>
        _dbContext.TermCourseOfferings
            .AsNoTracking()
            .AnyAsync(o => o.TermId == termId, cancellationToken);

    public Task<bool> HasOfferingsMissingScopesAsync(Guid termId, CancellationToken cancellationToken = default) =>
        _dbContext.TermCourseOfferings
            .AsNoTracking()
            .AnyAsync(o => o.TermId == termId && !o.Scopes.Any(), cancellationToken);
}
