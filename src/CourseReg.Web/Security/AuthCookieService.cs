using CourseReg.Contracts.Identity;

namespace CourseReg.Web.Security;

// Quản lý thuộc tính bảo mật cookie xác thực host-only theo ADR-05 và ADR-15.
public static class AuthCookieService
{
    public static void SetAuthCookies(HttpResponse response, AuthTokenPairResult tokens)
    {
        ArgumentNullException.ThrowIfNull(response);
        ArgumentNullException.ThrowIfNull(tokens);

        // Không gán Domain để cookie giữ chế độ host-only; luôn bật HttpOnly, Secure và SameSite=Strict.
        response.Cookies.Append(
            IdentityConstants.AccessCookieName,
            tokens.AccessToken,
            BuildCookieOptions(IdentityConstants.AccessCookiePath, tokens.AccessTokenExpiresAtUtc));

        // Cookie refresh chỉ gửi tới đúng đường dẫn handler /auth/refresh.
        response.Cookies.Append(
            IdentityConstants.RefreshCookieName,
            tokens.RefreshToken,
            BuildCookieOptions(IdentityConstants.RefreshCookiePath, tokens.RefreshAbsoluteExpiresAtUtc));
    }

    public static void ClearAuthCookies(HttpResponse response)
    {
        ArgumentNullException.ThrowIfNull(response);

        response.Cookies.Delete(
            IdentityConstants.AccessCookieName,
            BuildCookieOptions(IdentityConstants.AccessCookiePath, expiresUtc: null));

        response.Cookies.Delete(
            IdentityConstants.RefreshCookieName,
            BuildCookieOptions(IdentityConstants.RefreshCookiePath, expiresUtc: null));
    }

    private static CookieOptions BuildCookieOptions(string path, DateTimeOffset? expiresUtc) => new()
    {
        HttpOnly = true,
        Secure = true,
        SameSite = SameSiteMode.Strict,
        Path = path,
        IsEssential = true,
        Expires = expiresUtc
    };
}
