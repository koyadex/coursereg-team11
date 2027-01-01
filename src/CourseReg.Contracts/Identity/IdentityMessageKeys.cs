namespace CourseReg.Contracts.Identity;

// Khóa thông điệp ổn định đi kèm mã lỗi Identity phục vụ ánh xạ thông báo tiếng Việt chung, tránh lộ thông tin tài khoản.
public static class IdentityMessageKeys
{
    public const string InvalidCredentials = "identity.invalid_credentials";
    public const string InvalidRefreshToken = "identity.invalid_refresh_token";
    public const string SessionInvalid = "identity.session_invalid";
    public const string AccountLocked = "identity.account_locked";
    public const string AccountNotFound = "identity.account_not_found";
    public const string AuthenticationBusy = "identity.authentication_busy";
    public const string Forbidden = "identity.forbidden";
    public const string InvalidInput = "identity.invalid_input";
}
