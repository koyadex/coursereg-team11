namespace CourseReg.Contracts.CreditPolicy;

// Mã lỗi và mã lý do từ chối ổn định của CreditPolicy để lớp Web/API ánh xạ tiếng Việt hoặc ProblemDetails.
public static class CreditPolicyErrorCodes
{
    public const string CreditLimitExceeded = "CreditLimitExceeded";
    public const string InvalidCurrentActiveCredits = "InvalidCurrentActiveCredits";
    public const string InvalidRequestedSectionCredits = "InvalidRequestedSectionCredits";
    public const string CreditOverflow = "CreditOverflow";
}
