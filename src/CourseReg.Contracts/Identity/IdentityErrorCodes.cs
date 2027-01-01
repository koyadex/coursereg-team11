namespace CourseReg.Contracts.Identity;

// Các mã lỗi ổn định của module Identity để lớp Web/API ánh xạ sang tiếng Việt hoặc ProblemDetails.
public static class IdentityErrorCodes
{
    public const string InvalidCredentials = "InvalidCredentials";
    public const string InvalidRefreshToken = "InvalidRefreshToken";
    public const string SessionInvalid = "SessionInvalid";
    public const string AccountLocked = "AccountLocked";
    public const string AccountNotFound = "AccountNotFound";
    public const string AuthenticationBusy = "AuthenticationBusy";
    public const string InvalidInput = "InvalidInput";
}
