using CourseReg.Contracts.Common;

namespace CourseReg.Contracts.Identity;

// Hợp đồng xác thực JWT/refresh và thu hồi phiên đăng nhập của module Identity theo ADR-05.
public interface IIdentityAuthService
{
    Task<OperationResult<AuthTokenPairResult>> AuthenticateAsync(
        string loginId,
        string password,
        string correlationId,
        CancellationToken cancellationToken = default);

    Task<OperationResult<AuthTokenPairResult>> RefreshAsync(
        string refreshToken,
        string correlationId,
        CancellationToken cancellationToken = default);

    // Tra phiên sở hữu refresh token (kể cả token đã tiêu thụ hoặc phiên hết hạn), không thay đổi trạng thái và không chứng minh phiên còn hiệu lực.
    Task<RefreshSessionInfo?> FindRefreshSessionAsync(
        string refreshToken,
        CancellationToken cancellationToken = default);

    Task<OperationResult> LogoutAsync(
        Guid sessionId,
        string correlationId,
        CancellationToken cancellationToken = default);

    // Thu hồi toàn bộ family phiên của người dùng khi khóa tài khoản hoặc đổi mật khẩu.
    Task<OperationResult<int>> RevokeAllSessionsAsync(
        Guid userId,
        string reason,
        string correlationId,
        CancellationToken cancellationToken = default);
}
