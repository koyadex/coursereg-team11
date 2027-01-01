using CourseReg.Contracts.Common;

namespace CourseReg.Modules.Identity.Domain;

// Hồ sơ tài khoản Admin (Admin Khoa hoặc Admin cấp cao) kèm bất biến phạm vi Khoa được kiểm tra cả ở Domain và DB.
public sealed class AdminAccount
{
    private AdminAccount()
    {
        LoginId = string.Empty;
        UserAccount = null!;
    }

    private AdminAccount(
        UserAccount userAccount,
        string loginId,
        ActorRole role,
        Guid? facultyId)
    {
        Id = userAccount.Id;
        UserAccount = userAccount;
        LoginId = loginId;
        Role = role;
        FacultyId = facultyId;
    }

    public Guid Id { get; private set; }

    public string LoginId { get; private set; }

    public ActorRole Role { get; private set; }

    public Guid? FacultyId { get; private set; }

    public UserAccount UserAccount { get; private set; }

    public bool IsLocked => UserAccount.IsLocked;

    public static AdminAccount Create(
        UserAccount userAccount,
        string loginId,
        ActorRole role,
        Guid? facultyId)
    {
        ArgumentNullException.ThrowIfNull(userAccount);

        string normalizedLoginId = UserAccount.NormalizeLoginId(loginId);
        if (!string.Equals(normalizedLoginId, userAccount.NormalizedLoginId, StringComparison.Ordinal))
        {
            throw new IdentityDomainException("Admin login ID must match the linked user login ID.");
        }

        ValidateAdminRoleAndScope(role, facultyId);

        if (userAccount.Role != role)
        {
            throw new IdentityDomainException("Admin role must match the linked user account role.");
        }

        return new AdminAccount(userAccount, loginId.Trim(), role, facultyId);
    }

    // Thay đổi vai trò/phạm vi Khoa của Admin; request kế tiếp sẽ đọc trực tiếp giá trị mới từ DB.
    public void ChangeScope(ActorRole newRole, Guid? newFacultyId, DateTimeOffset nowUtc)
    {
        ValidateAdminRoleAndScope(newRole, newFacultyId);
        UserAccount.UpdateAdminRole(newRole, nowUtc);
        Role = newRole;
        FacultyId = newFacultyId;
    }

    public void Lock(DateTimeOffset nowUtc) => UserAccount.Lock(nowUtc);

    public void Unlock(DateTimeOffset nowUtc) => UserAccount.Unlock(nowUtc);

    public void EnsureActive() => UserAccount.EnsureActive();

    private static void ValidateAdminRoleAndScope(ActorRole role, Guid? facultyId)
    {
        if (role is not (ActorRole.FacultyAdmin or ActorRole.SystemAdmin))
        {
            throw new IdentityDomainException("Admin role must be FacultyAdmin or SystemAdmin.");
        }

        if (role == ActorRole.FacultyAdmin && (facultyId is null || facultyId == Guid.Empty))
        {
            throw new IdentityDomainException("FacultyAdmin must have a valid faculty ID.");
        }

        if (role == ActorRole.SystemAdmin && facultyId is not null)
        {
            throw new IdentityDomainException("SystemAdmin cannot be scoped to a single faculty.");
        }
    }
}
