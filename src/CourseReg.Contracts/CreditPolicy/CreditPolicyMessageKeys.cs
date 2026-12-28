namespace CourseReg.Contracts.CreditPolicy;

// Khóa thông điệp ổn định đi kèm mã lỗi của CreditPolicy phục vụ ánh xạ tài nguyên hiển thị tiếng Việt ở lớp Web.
public static class CreditPolicyMessageKeys
{
    public const string CreditLimitExceeded = "credit_policy.credit_limit_exceeded";
    public const string InvalidCurrentActiveCredits = "credit_policy.invalid_current_active_credits";
    public const string InvalidRequestedSectionCredits = "credit_policy.invalid_requested_section_credits";
    public const string CreditOverflow = "credit_policy.credit_overflow";
}
