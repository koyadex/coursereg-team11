using CourseReg.Contracts.Identity;

namespace CourseReg.Web.Presentation;

// Tập trung thông điệp lỗi tiếng Việt cho luồng xác thực để không lộ thông tin tài khoản, stack trace hoặc SQL.
public static class AuthErrorMessages
{
    public const string InvalidCredentials =
        "Thông tin đăng nhập không đúng hoặc tài khoản không thể truy cập.";

    public const string InvalidRefreshToken =
        "Phiên đăng nhập đã hết hạn hoặc không còn hiệu lực. Vui lòng đăng nhập lại.";

    public const string SessionInvalid =
        "Phiên đăng nhập không hợp lệ hoặc đã hết hạn. Vui lòng đăng nhập lại.";

    public const string InvalidInput =
        "Dữ liệu gửi lên không hợp lệ. Vui lòng kiểm tra lại.";

    public const string Forbidden =
        "Bạn không có quyền truy cập tài nguyên này.";

    public const string TooManyRequests =
        "Bạn đã gửi quá nhiều yêu cầu đăng nhập. Vui lòng chờ một lát rồi thử lại.";

    public const string AuthenticationBusy =
        "Hệ thống đang xử lý nhiều lượt đăng nhập. Vui lòng thử lại sau ít giây.";

    public const string InvalidCsrf =
        "Yêu cầu không hợp lệ hoặc biểu mẫu đã hết hạn. Vui lòng tải lại trang và thử lại.";

    public const string UnexpectedError =
        "Đã xảy ra lỗi hệ thống. Vui lòng thử lại sau.";

    public static string FromErrorCode(string? errorCode) => errorCode switch
    {
        IdentityErrorCodes.InvalidCredentials => InvalidCredentials,
        IdentityErrorCodes.InvalidRefreshToken => InvalidRefreshToken,
        IdentityErrorCodes.SessionInvalid => SessionInvalid,
        IdentityErrorCodes.AccountLocked => SessionInvalid,
        IdentityErrorCodes.AuthenticationBusy => AuthenticationBusy,
        IdentityErrorCodes.InvalidInput => InvalidInput,
        _ => InvalidCredentials
    };
}
