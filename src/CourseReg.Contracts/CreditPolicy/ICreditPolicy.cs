using CourseReg.Contracts.Common;

namespace CourseReg.Contracts.CreditPolicy;

// Hợp đồng thuần, đồng bộ để đánh giá hạn mức tín chỉ mỗi học kỳ; không phụ thuộc DB, lock hay học lực.
public interface ICreditPolicy
{
    // Hạn mức tín chỉ ghi danh hiện hành tối đa trong một học kỳ theo REQ-CREDIT-01.
    int MaxCreditsPerTerm { get; }

    // Trả về OperationResult thất bại nếu đầu vào không hợp lệ/tràn số; ngược lại trả CreditDecision (cho phép hoặc từ chối vượt trần).
    OperationResult<CreditDecision> Evaluate(int currentActiveCredits, int requestedSectionCredits);
}
