using CourseReg.Modules.Catalog.Domain.ValueObjects;

namespace CourseReg.Modules.Catalog.Domain.Entities;

// Thực thể đơn giá tín chỉ gốc theo năm học (VND, không âm, lưu kèm phiên bản nguồn).
public sealed class FeeRate
{
    public const int SourceVersionMaxLength = 64;

    private FeeRate()
    {
        AmountPerCredit = Money.Zero;
        SourceVersion = string.Empty;
    }

    private FeeRate(
        Guid id,
        Guid schoolYearId,
        Money amountPerCredit,
        string sourceVersion,
        Guid? importBatchId,
        DateTimeOffset createdAtUtc)
    {
        Id = id;
        SchoolYearId = schoolYearId;
        AmountPerCredit = amountPerCredit;
        SourceVersion = sourceVersion;
        ImportBatchId = importBatchId;
        CreatedAtUtc = createdAtUtc;
    }

    public Guid Id { get; private set; }

    public Guid SchoolYearId { get; private set; }

    public Money AmountPerCredit { get; private set; }

    public string SourceVersion { get; private set; }

    public Guid? ImportBatchId { get; private set; }

    public DateTimeOffset CreatedAtUtc { get; private set; }

    public L2ImportBatch? ImportBatch { get; private set; }

    public static FeeRate Create(
        Guid schoolYearId,
        Money amountPerCredit,
        string sourceVersion,
        DateTimeOffset createdAtUtc,
        Guid? importBatchId = null,
        Guid? id = null)
    {
        ArgumentNullException.ThrowIfNull(amountPerCredit);

        Guid feeRateId = id.HasValue ? DomainGuards.EnsureNonEmptyId(id.Value, nameof(id)) : Guid.NewGuid();
        Guid validSchoolYearId = DomainGuards.EnsureNonEmptyId(schoolYearId, nameof(schoolYearId));
        Guid? validBatchId = importBatchId.HasValue
            ? DomainGuards.EnsureNonEmptyId(importBatchId.Value, nameof(importBatchId))
            : null;

        return new FeeRate(
            feeRateId,
            validSchoolYearId,
            amountPerCredit,
            DomainGuards.EnsureName(sourceVersion, nameof(sourceVersion), SourceVersionMaxLength),
            validBatchId,
            DomainGuards.ToUtc(createdAtUtc));
    }

    public void UpdateAmount(Money amountPerCredit)
    {
        ArgumentNullException.ThrowIfNull(amountPerCredit);
        AmountPerCredit = amountPerCredit;
    }
}
