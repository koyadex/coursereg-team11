namespace CourseReg.Contracts.Identity;

// Hằng số vòng đời token, tên cookie và tên claim kỹ thuật dùng chung giữa module Identity và lớp Web theo ADR-05.
public static class IdentityConstants
{
    public const int AccessTokenLifetimeMinutes = 15;
    public const int RefreshTokenIdleLifetimeDays = 7;
    public const int RefreshTokenAbsoluteLifetimeDays = 30;
    public const int RefreshTokenEntropyBytes = 32; // 256 bit

    public static readonly TimeSpan AccessTokenLifetime = TimeSpan.FromMinutes(AccessTokenLifetimeMinutes);
    public static readonly TimeSpan RefreshTokenIdleLifetime = TimeSpan.FromDays(RefreshTokenIdleLifetimeDays);
    public static readonly TimeSpan RefreshTokenAbsoluteLifetime = TimeSpan.FromDays(RefreshTokenAbsoluteLifetimeDays);

    public const string AccessCookieName = "cr_access";
    public const string RefreshCookieName = "cr_refresh";
    public const string AccessCookiePath = "/";
    public const string RefreshCookiePath = "/auth/refresh";

    // JWT chỉ mang các claim kỹ thuật cần thiết; không dùng claim role/scope làm nguồn phân quyền.
    public const string SubjectClaimType = "sub";
    public const string SessionIdClaimType = "sid";
    public const string TokenIdClaimType = "jti";

    public const int LoginIdMaxLength = 64;
    public const int FullNameMaxLength = 200;
    public const int PasswordMaxLength = 1024;
    public const int RevokeReasonMaxLength = 100;
}
