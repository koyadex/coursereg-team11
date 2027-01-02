namespace CourseReg.Contracts.Catalog;

// Một lỗi kiểm tra dữ liệu L2 gắn rõ kỳ, loại thực thể, số dòng nguồn, mã đối tượng và mã lỗi.
public sealed record ValidationIssue(
    Guid TermId,
    string Entity,
    int LineNumber,
    string? ItemCode,
    string ErrorCode,
    string Message);

// Nhóm lỗi theo loại thực thể để hiển thị báo cáo staging rõ ràng theo DOC-DESIGN-001 mục 8.1.
public sealed record ValidationIssueGroup(
    string Entity,
    int Count,
    IReadOnlyList<ValidationIssue> Issues);

// Báo cáo kiểm duyệt gói L2; chỉ gói IsValid == true mới được phép chuyển sang Active.
public sealed record ValidationReport
{
    private ValidationReport(
        Guid termId,
        string sourceVersion,
        string checksumSha256,
        bool isValid,
        IReadOnlyList<ValidationIssue> errors,
        IReadOnlyList<ValidationIssueGroup> groups)
    {
        TermId = termId;
        SourceVersion = sourceVersion;
        ChecksumSha256 = checksumSha256;
        IsValid = isValid;
        Errors = errors;
        Groups = groups;
    }

    public Guid TermId { get; }

    public string SourceVersion { get; }

    public string ChecksumSha256 { get; }

    public bool IsValid { get; }

    public IReadOnlyList<ValidationIssue> Errors { get; }

    public IReadOnlyList<ValidationIssueGroup> Groups { get; }

    public static ValidationReport CreateValid(Guid termId, string sourceVersion, string checksumSha256) =>
        new(termId, sourceVersion, checksumSha256, isValid: true, [], []);

    public static ValidationReport CreateInvalid(
        Guid termId,
        string sourceVersion,
        string checksumSha256,
        IReadOnlyList<ValidationIssue> errors)
    {
        ArgumentNullException.ThrowIfNull(errors);

        if (errors.Count == 0)
        {
            return CreateValid(termId, sourceVersion, checksumSha256);
        }

        ValidationIssue[] snapshot = [.. errors];
        ValidationIssueGroup[] groups = snapshot
            .GroupBy(issue => issue.Entity, StringComparer.OrdinalIgnoreCase)
            .OrderBy(group => group.Key, StringComparer.OrdinalIgnoreCase)
            .Select(group => new ValidationIssueGroup(
                group.Key,
                group.Count(),
                [.. group.OrderBy(issue => issue.LineNumber)]))
            .ToArray();

        return new ValidationReport(termId, sourceVersion, checksumSha256, isValid: false, snapshot, groups);
    }

    // Tạo bản tóm tắt ngắn gọn (không chứa PII) để lưu vào l2_import_batch.validation_summary.
    public string ToSummary(int maxLength = 2000)
    {
        if (IsValid)
        {
            return "Validation passed with 0 errors.";
        }

        string groupCounts = string.Join(
            ", ",
            Groups.Select(g => $"{g.Entity}: {g.Count}"));

        string summary = $"Validation failed ({Errors.Count} error(s)): {groupCounts}.";
        return summary.Length <= maxLength ? summary : summary[..maxLength];
    }
}
