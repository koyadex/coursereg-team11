using CourseReg.Contracts.CreditPolicy;

namespace CourseReg.Modules.CreditPolicy.Domain;

// Quy tắc hạn mức tín chỉ chung theo REQ-CREDIT-01: lấy mức trần duy nhất từ contract, không xét học lực hay ngoại lệ cá nhân.
public static class CreditLimit
{
    public static Credits MaxPerTerm { get; } = Credits.CreatePositive(CreditPolicyConstants.MaxCreditsPerTerm);

    // Chấp nhận tổng dự kiến nhỏ hơn hoặc bằng mức trần (đúng 20 vẫn hợp lệ).
    public static bool IsWithinLimit(Credits projectedTotal)
    {
        ArgumentNullException.ThrowIfNull(projectedTotal);
        return projectedTotal.Value <= MaxPerTerm.Value;
    }
}
