using CourseReg.Contracts.Common;
using CourseReg.Contracts.Identity;

namespace CourseReg.Web.Presentation;

// Tập trung thông điệp tiếng Việt cho màn hình A-04 và REST API quản lý tài khoản Sinh viên, không lộ dữ liệu ngoài phạm vi quyền.
public static class AdminStudentMessages
{
    public const string PageTitle = "Tài khoản Sinh viên";
    public const string InvalidPagination =
        "Thông tin phân trang không hợp lệ. Trang phải từ 1 trở lên và kích thước trang từ 1 đến 100.";
    public const string InvalidQuery =
        "MSSV cần tìm không hợp lệ. Vui lòng nhập tối đa 64 ký tự và không dùng ký tự đặc biệt ẩn.";
    public const string InvalidStudentId = "Mã định danh tài khoản Sinh viên không hợp lệ.";
    public const string InvalidLockRequest =
        "Yêu cầu cập nhật trạng thái khóa không hợp lệ. Vui lòng cung cấp giá trị isLocked.";
    public const string InvalidAction = "Thao tác xác nhận không hợp lệ.";
    public const string StudentNotFound = "Không tìm thấy tài khoản Sinh viên.";
    public const string Forbidden = "Bạn không có quyền thao tác với tài khoản Sinh viên này.";
    public const string EmptyResults = "Không tìm thấy tài khoản Sinh viên phù hợp.";
    public const string StatusActive = "Đang hoạt động";
    public const string StatusLocked = "Đang bị khóa";

    public const string LockConsequence =
        "Ghi danh hiện hành của Sinh viên vẫn giữ chỗ. Tài khoản bị khóa sẽ bị đăng xuất khỏi mọi thiết bị và không thể thao tác, kể cả tự hủy ghi danh.";
    public const string UnlockConsequence =
        "Sinh viên có thể đăng nhập và thao tác trở lại khi có đợt đăng ký phù hợp.";

    public static string LockedSuccess(string studentCode) => $"Đã khóa tài khoản {studentCode}.";

    public static string UnlockedSuccess(string studentCode) => $"Đã mở khóa tài khoản {studentCode}.";

    public static string StatusLabel(bool isLocked) => isLocked ? StatusLocked : StatusActive;

    public static string FromErrorCode(string? errorCode) => errorCode switch
    {
        CommonErrorCodes.Forbidden => Forbidden,
        IdentityErrorCodes.AccountNotFound => StudentNotFound,
        IdentityErrorCodes.InvalidInput => InvalidLockRequest,
        _ => AuthErrorMessages.UnexpectedError
    };
}
