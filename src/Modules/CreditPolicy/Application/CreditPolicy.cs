using CourseReg.Contracts.Common;
using CourseReg.Contracts.CreditPolicy;
using CourseReg.Modules.CreditPolicy.Domain;

namespace CourseReg.Modules.CreditPolicy.Application;

// Triển khai thuần hợp đồng ICreditPolicy theo REQ-CREDIT-01; không I/O, không DB, không transaction và không biết vai trò/học lực.
public sealed class CreditPolicy : ICreditPolicy
{
    public int MaxCreditsPerTerm => CreditLimit.MaxPerTerm.Value;

    public OperationResult<CreditDecision> Evaluate(int currentActiveCredits, int requestedSectionCredits)
    {
        // Tổng tín chỉ hiện hành được phép bằng 0 khi Sinh viên chưa có lớp hiệu lực trong học kỳ.
        if (!Credits.TryCreate(currentActiveCredits, out Credits? currentCredits))
        {
            return OperationResult.Failure<CreditDecision>(
                CreditPolicyErrorCodes.InvalidCurrentActiveCredits,
                CreditPolicyMessageKeys.InvalidCurrentActiveCredits);
        }

        // Số tín chỉ của lớp học phần yêu cầu phải lớn hơn 0.
        if (!Credits.TryCreatePositive(requestedSectionCredits, out Credits? requestedCredits))
        {
            return OperationResult.Failure<CreditDecision>(
                CreditPolicyErrorCodes.InvalidRequestedSectionCredits,
                CreditPolicyMessageKeys.InvalidRequestedSectionCredits);
        }

        // Chặn tràn số int trước khi so sánh hạn mức.
        if (!currentCredits.TryAdd(requestedCredits, out Credits? projectedCredits))
        {
            return OperationResult.Failure<CreditDecision>(
                CreditPolicyErrorCodes.CreditOverflow,
                CreditPolicyMessageKeys.CreditOverflow);
        }

        if (CreditLimit.IsWithinLimit(projectedCredits))
        {
            return OperationResult.Success(
                CreditDecision.Allow(currentCredits.Value, requestedCredits.Value, MaxCreditsPerTerm));
        }

        ErrorInfo denialReason = ErrorInfo.Create(
            CreditPolicyErrorCodes.CreditLimitExceeded,
            CreditPolicyMessageKeys.CreditLimitExceeded);

        return OperationResult.Success(
            CreditDecision.Deny(currentCredits.Value, requestedCredits.Value, MaxCreditsPerTerm, denialReason));
    }
}
