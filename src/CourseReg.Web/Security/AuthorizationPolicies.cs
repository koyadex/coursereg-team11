using CourseReg.Contracts.Common;

namespace CourseReg.Web.Security;

// Định nghĩa các chính sách phân quyền dựa trên vai trò đọc mới từ DB ở mỗi request theo ADR-05.
public static class AuthorizationPolicies
{
    public const string RequireAuthenticated = "RequireAuthenticated";
    public const string StudentOnly = "StudentOnly";
    public const string AdminOnly = "AdminOnly";
    public const string SystemAdminOnly = "SystemAdminOnly";

    public static void Configure(Microsoft.AspNetCore.Authorization.AuthorizationOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);

        options.AddPolicy(RequireAuthenticated, policy =>
            policy.RequireAuthenticatedUser());

        options.AddPolicy(StudentOnly, policy =>
            policy.RequireAuthenticatedUser()
                .RequireRole(nameof(ActorRole.Student)));

        options.AddPolicy(AdminOnly, policy =>
            policy.RequireAuthenticatedUser()
                .RequireRole(nameof(ActorRole.FacultyAdmin), nameof(ActorRole.SystemAdmin)));

        options.AddPolicy(SystemAdminOnly, policy =>
            policy.RequireAuthenticatedUser()
                .RequireRole(nameof(ActorRole.SystemAdmin)));
    }
}
