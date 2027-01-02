using CourseReg.Contracts.Catalog;

namespace CourseReg.Modules.Catalog.Application;

// Hợp đồng kiểm tra phạm vi học phần mở trong kỳ (hỗ trợ DIP/DI & unit test).
public interface ICourseScopeResolver
{
    bool IsEligible(
        IReadOnlyCollection<CourseScopeDto> scopes,
        Guid? studentFacultyId,
        Guid? studentMajorId);
}

// Dịch vụ thuần xác định phạm vi hợp (union) của học phần mở trong kỳ theo REQ-ELIG-01 / TEST-07.
public sealed class CourseScopeResolver : ICourseScopeResolver
{
    // Mặc định từ chối: không có scope nào hoặc thiếu thông tin Khoa/Ngành cho scope hạn chế sẽ trả về false.
    public bool IsEligible(
        IReadOnlyCollection<CourseScopeDto> scopes,
        Guid? studentFacultyId,
        Guid? studentMajorId)
    {
        ArgumentNullException.ThrowIfNull(scopes);

        if (scopes.Count == 0)
        {
            return false;
        }

        Guid? validFacultyId = studentFacultyId is { } fid && fid != Guid.Empty ? fid : null;
        Guid? validMajorId = studentMajorId is { } mid && mid != Guid.Empty ? mid : null;

        foreach (CourseScopeDto scope in scopes)
        {
            switch (scope.ScopeType)
            {
                case CatalogScopeKind.University:
                    return true;
                case CatalogScopeKind.Faculty when validFacultyId.HasValue && scope.ScopeId == validFacultyId:
                    return true;
                case CatalogScopeKind.Major when validMajorId.HasValue && scope.ScopeId == validMajorId:
                    return true;
            }
        }

        return false;
    }
}
