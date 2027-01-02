namespace CourseReg.Modules.Catalog.Domain.Entities;

// Trạng thái lô nạp dữ liệu L2 theo ADR-06.
public enum ImportBatchStatus
{
    Staged = 1,
    Active = 2,
    Rejected = 3
}

// Thực thể quản lý phiên bản và trạng thái kiểm duyệt của gói dữ liệu L2 theo học kỳ.
public sealed class L2ImportBatch
{
    public const int SourceVersionMaxLength = 64;
    public const int ChecksumMaxLength = 64;
    public const int ValidationSummaryMaxLength = 2000;

    private L2ImportBatch()
    {
        SourceVersion = string.Empty;
        ChecksumSha256 = string.Empty;
    }

    private L2ImportBatch(
        Guid id,
        Guid termId,
        string sourceVersion,
        string checksumSha256,
        ImportBatchStatus status,
        string? validationSummary,
        DateTimeOffset createdAtUtc,
        DateTimeOffset? activatedAtUtc,
        DateTimeOffset? rejectedAtUtc)
    {
        Id = id;
        TermId = termId;
        SourceVersion = sourceVersion;
        ChecksumSha256 = checksumSha256;
        Status = status;
        ValidationSummary = validationSummary;
        CreatedAtUtc = createdAtUtc;
        ActivatedAtUtc = activatedAtUtc;
        RejectedAtUtc = rejectedAtUtc;
    }

    public Guid Id { get; private set; }

    public Guid TermId { get; private set; }

    public string SourceVersion { get; private set; }

    public string ChecksumSha256 { get; private set; }

    public ImportBatchStatus Status { get; private set; }

    public string? ValidationSummary { get; private set; }

    public DateTimeOffset CreatedAtUtc { get; private set; }

    public DateTimeOffset? ActivatedAtUtc { get; private set; }

    public DateTimeOffset? RejectedAtUtc { get; private set; }

    public static L2ImportBatch Create(
        Guid termId,
        string sourceVersion,
        string checksumSha256,
        DateTimeOffset createdAtUtc,
        string? validationSummary = null,
        Guid? id = null)
    {
        Guid batchId = id.HasValue ? DomainGuards.EnsureNonEmptyId(id.Value, nameof(id)) : Guid.NewGuid();
        Guid validTermId = DomainGuards.EnsureNonEmptyId(termId, nameof(termId));
        string normalizedVersion = DomainGuards.EnsureName(sourceVersion, nameof(sourceVersion), SourceVersionMaxLength);
        string normalizedChecksum = NormalizeChecksum(checksumSha256);
        string? normalizedSummary = NormalizeSummary(validationSummary);

        return new L2ImportBatch(
            batchId,
            validTermId,
            normalizedVersion,
            normalizedChecksum,
            ImportBatchStatus.Staged,
            normalizedSummary,
            DomainGuards.ToUtc(createdAtUtc),
            activatedAtUtc: null,
            rejectedAtUtc: null);
    }

    public void MarkActivated(DateTimeOffset activatedAtUtc, string? summary = null)
    {
        if (Status != ImportBatchStatus.Staged)
        {
            throw new CatalogDomainException(
                CatalogErrorCodes.InvalidBatchTransition,
                $"Only a staged batch can be activated. Current status: {Status}.");
        }

        Status = ImportBatchStatus.Active;
        ActivatedAtUtc = DomainGuards.ToUtc(activatedAtUtc);
        if (summary is not null)
        {
            ValidationSummary = NormalizeSummary(summary);
        }
    }

    public void MarkRejected(DateTimeOffset rejectedAtUtc, string summary)
    {
        if (Status != ImportBatchStatus.Staged)
        {
            throw new CatalogDomainException(
                CatalogErrorCodes.InvalidBatchTransition,
                $"Only a staged batch can be rejected. Current status: {Status}.");
        }

        Status = ImportBatchStatus.Rejected;
        RejectedAtUtc = DomainGuards.ToUtc(rejectedAtUtc);
        ValidationSummary = DomainGuards.EnsureName(summary, nameof(summary), ValidationSummaryMaxLength);
    }

    private static string NormalizeChecksum(string checksumSha256)
    {
        if (string.IsNullOrWhiteSpace(checksumSha256))
        {
            throw new CatalogDomainException(
                CatalogErrorCodes.InvalidChecksum,
                "SHA-256 checksum cannot be empty.");
        }

        string normalized = checksumSha256.Trim().ToLowerInvariant();
        if (normalized.Length != ChecksumMaxLength || !normalized.All(char.IsAsciiHexDigit))
        {
            throw new CatalogDomainException(
                CatalogErrorCodes.InvalidChecksum,
                "SHA-256 checksum must be a 64-character hexadecimal string.");
        }

        return normalized;
    }

    private static string? NormalizeSummary(string? summary)
    {
        if (string.IsNullOrWhiteSpace(summary))
        {
            return null;
        }

        string trimmed = summary.Trim();
        if (trimmed.Length > ValidationSummaryMaxLength)
        {
            throw new CatalogDomainException(
                CatalogErrorCodes.InvalidName,
                $"Validation summary cannot exceed {ValidationSummaryMaxLength} characters.");
        }

        return trimmed;
    }
}
