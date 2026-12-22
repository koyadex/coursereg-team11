using CourseReg.Contracts.Common;

namespace CourseReg.Contracts.CreditPolicy;

// Kết quả đánh giá hạn mức tín chỉ bất biến; khóa constructor để ngăn tạo trạng thái mâu thuẫn.
public sealed record CreditDecision
{
    private CreditDecision(
        bool isAllowed,
        int currentActiveCredits,
        int requestedSectionCredits,
        int projectedActiveCredits,
        int maxCredits,
        ErrorInfo? reason)
    {
        IsAllowed = isAllowed;
        CurrentActiveCredits = currentActiveCredits;
        RequestedSectionCredits = requestedSectionCredits;
        ProjectedActiveCredits = projectedActiveCredits;
        MaxCredits = maxCredits;
        Reason = reason;
    }

    public bool IsAllowed { get; }

    public int CurrentActiveCredits { get; }

    public int RequestedSectionCredits { get; }

    public int ProjectedActiveCredits { get; }

    public int MaxCredits { get; }

    // Luôn null khi được chấp nhận và luôn có mã lý do/khóa thông điệp khi bị từ chối.
    public ErrorInfo? Reason { get; }

    public static CreditDecision Allow(int currentActiveCredits, int requestedSectionCredits, int maxCredits)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(currentActiveCredits);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(requestedSectionCredits);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maxCredits);

        // Dùng long khi cộng để kiểm tra tràn số int và bảo đảm tổng dự kiến không vượt hạn mức.
        long projected = (long)currentActiveCredits + requestedSectionCredits;
        if (projected > maxCredits)
        {
            throw new InvalidOperationException("Allowed credit decision cannot exceed the maximum credits limit.");
        }

        return new CreditDecision(
            true,
            currentActiveCredits,
            requestedSectionCredits,
            (int)projected,
            maxCredits,
            null);
    }

    public static CreditDecision Deny(
        int currentActiveCredits,
        int requestedSectionCredits,
        int maxCredits,
        ErrorInfo reason)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(currentActiveCredits);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(requestedSectionCredits);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maxCredits);
        ArgumentNullException.ThrowIfNull(reason);

        // Chỉ chấp nhận trạng thái từ chối khi tổng dự kiến thực sự vượt hạn mức và không tràn kiểu int.
        long projected = (long)currentActiveCredits + requestedSectionCredits;
        if (projected > int.MaxValue)
        {
            throw new ArgumentOutOfRangeException(
                nameof(requestedSectionCredits),
                requestedSectionCredits,
                "Projected active credits exceed the supported integer range.");
        }

        if (projected <= maxCredits)
        {
            throw new InvalidOperationException("Denied credit decision must exceed the maximum credits limit.");
        }

        return new CreditDecision(
            false,
            currentActiveCredits,
            requestedSectionCredits,
            (int)projected,
            maxCredits,
            reason);
    }
}
