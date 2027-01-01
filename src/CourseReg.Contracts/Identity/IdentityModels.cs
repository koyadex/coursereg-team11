using CourseReg.Contracts.Common;

namespace CourseReg.Contracts.Identity;

// Thông tin hiển thị tối thiểu của người dùng đã xác thực; không bao giờ chứa password hash hay dữ liệu nhạy cảm.
public sealed record AuthenticatedUserView(
    Guid UserId,
    string LoginId,
    string FullName,
    ActorRole Role,
    Guid? FacultyId);

// Cặp access JWT và refresh token opaque trả về sau khi đăng nhập hoặc xoay vòng token thành công.
public sealed record AuthTokenPairResult(
    string AccessToken,
    DateTimeOffset AccessTokenExpiresAtUtc,
    string RefreshToken,
    DateTimeOffset RefreshIdleExpiresAtUtc,
    DateTimeOffset RefreshAbsoluteExpiresAtUtc,
    Guid SessionId,
    AuthenticatedUserView User);

// Phiên và chủ sở hữu tương ứng với một refresh token.
public sealed record RefreshSessionInfo(Guid SessionId, Guid UserId);

// Dữ liệu đầu vào tối thiểu của thao tác đăng nhập REST API / Razor.
public sealed record LoginRequest(string LoginId, string Password);

// Dữ liệu đầu vào tối thiểu của thao tác xoay vòng refresh token qua JSON API.
public sealed record RefreshTokenRequest(string RefreshToken);

// Dữ liệu trạng thái truy cập và phạm vi Khoa/Ngành/Khóa của Sinh viên (chuẩn bị cho Registration/Fees/TASK-11).
public sealed record StudentAccessInfo(
    Guid StudentId,
    StudentAccessStatus Status,
    Guid? FacultyId,
    Guid? MajorId,
    Guid? CohortId);

// Kết quả trích xuất claim kỹ thuật từ access JWT đã xác minh chữ ký/issuer/audience/kid/hạn.
public sealed record ValidatedAccessToken(
    Guid UserId,
    Guid SessionId,
    string TokenId,
    DateTimeOffset ExpiresAtUtc);
