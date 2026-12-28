namespace CourseReg.Contracts.CreditPolicy;

// Hằng số chính sách tín chỉ dùng chung theo REQ-CREDIT-01 để tránh lặp lại con số giới hạn ở các module khác.
public static class CreditPolicyConstants
{
    // Trần tín chỉ ghi danh hiện hành tối đa mỗi học kỳ áp dụng chung cho mọi Sinh viên, không xét học lực.
    public const int MaxCreditsPerTerm = 20;
}
