using CourseReg.Contracts.Identity;

namespace CourseReg.Web.Security;

// Quản lý thuộc tính bảo mật cookie xác thực host-only theo ADR-05 và ADR-15.
public static class AuthCookieService
{
    public static void SetAuthCookies(HttpResponse response, AuthTokenPairResult tokens)
    {
        ArgumentNullException.ThrowIfNull(response);
        ArgumentNullException.ThrowIfNull(tokens);

        bool secure = RequiresSecureCookies(response.HttpContext);

        // Không gán Domain để cookie giữ chế độ host-only; luôn bật HttpOnly và SameSite=Strict.
        response.Cookies.Append(
            IdentityConstants.AccessCookieName,
            tokens.AccessToken,
            BuildCookieOptions(IdentityConstants.AccessCookiePath, tokens.AccessTokenExpiresAtUtc, secure));

        // Cookie refresh chỉ gửi tới đúng đường dẫn handler /auth/refresh.
        response.Cookies.Append(
            IdentityConstants.RefreshCookieName,
            tokens.RefreshToken,
            BuildCookieOptions(IdentityConstants.RefreshCookiePath, tokens.RefreshAbsoluteExpiresAtUtc, secure));
    }

    public static void ClearAuthCookies(HttpResponse response)
    {
        ArgumentNullException.ThrowIfNull(response);

        bool secure = RequiresSecureCookies(response.HttpContext);

        response.Cookies.Delete(
            IdentityConstants.AccessCookieName,
            BuildCookieOptions(IdentityConstants.AccessCookiePath, expiresUtc: null, secure));

        response.Cookies.Delete(
            IdentityConstants.RefreshCookieName,
            BuildCookieOptions(IdentityConstants.RefreshCookiePath, expiresUtc: null, secure));
    }

    // Cookie luôn Secure; ngoại lệ duy nhất là Development chạy HTTP thuần (Docker Compose dev/demo).
    private static bool RequiresSecureCookies(HttpContext context) =>
        context.Request.IsHttps
        || !context.RequestServices.GetRequiredService<IHostEnvironment>().IsDevelopment();

    private static CookieOptions BuildCookieOptions(string path, DateTimeOffset? expiresUtc, bool secure) => new()
    {
        HttpOnly = true,
        Secure = secure,
        SameSite = SameSiteMode.Strict,
        Path = path,
        IsEssential = true,
        Expires = expiresUtc
    };
}
