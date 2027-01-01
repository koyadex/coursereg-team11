using CourseReg.Contracts.Common;
using CourseReg.Contracts.Identity;

namespace CourseReg.Modules.Identity.Domain;

// Thực thể gốc lưu thông tin định danh đăng nhập, credential Argon2id, vai trò hiện hành và trạng thái khóa tài khoản.
public sealed class UserAccount
{
    private UserAccount()
    {
        LoginId = string.Empty;
        NormalizedLoginId = string.Empty;
        FullName = string.Empty;
        PasswordHash = string.Empty;
    }

    private UserAccount(
        Guid id,
        string loginId,
        string normalizedLoginId,
        string fullName,
        ActorRole role,
        string passwordHash,
        DateTimeOffset createdAtUtc)
    {
        Id = id;
        LoginId = loginId;
        NormalizedLoginId = normalizedLoginId;
        FullName = fullName;
        Role = role;
        PasswordHash = passwordHash;
        IsLocked = false;
        LockedAtUtc = null;
        CreatedAtUtc = createdAtUtc;
        UpdatedAtUtc = createdAtUtc;
    }

    public Guid Id { get; private set; }

    public string LoginId { get; private set; }

    public string NormalizedLoginId { get; private set; }

    public string FullName { get; private set; }

    public ActorRole Role { get; private set; }

    // Chỉ lưu chuỗi băm PHC Argon2id; tuyệt đối không lưu hoặc ghi log mật khẩu gốc.
    public string PasswordHash { get; private set; }

    public bool IsLocked { get; private set; }

    public DateTimeOffset? LockedAtUtc { get; private set; }

    public DateTimeOffset CreatedAtUtc { get; private set; }

    public DateTimeOffset UpdatedAtUtc { get; private set; }

    public static string NormalizeLoginId(string loginId)
    {
        if (string.IsNullOrWhiteSpace(loginId))
        {
            throw new IdentityDomainException("Login ID cannot be empty.");
        }

        string trimmed = loginId.Trim();
        if (trimmed.Length > IdentityConstants.LoginIdMaxLength)
        {
            throw new IdentityDomainException($"Login ID cannot exceed {IdentityConstants.LoginIdMaxLength} characters.");
        }

        return trimmed.ToUpperInvariant();
    }

    public static UserAccount CreateForStudent(
        Guid id,
        string studentCode,
        string fullName,
        string passwordHash,
        DateTimeOffset nowUtc) =>
        CreateCore(id, studentCode, fullName, ActorRole.Student, passwordHash, nowUtc);

    public static UserAccount CreateForAdmin(
        Guid id,
        string loginId,
        string fullName,
        ActorRole role,
        string passwordHash,
        DateTimeOffset nowUtc)
    {
        if (role is not (ActorRole.FacultyAdmin or ActorRole.SystemAdmin))
        {
            throw new IdentityDomainException("Admin accounts must have role FacultyAdmin or SystemAdmin.");
        }

        return CreateCore(id, loginId, fullName, role, passwordHash, nowUtc);
    }

    public void Lock(DateTimeOffset nowUtc)
    {
        if (IsLocked)
        {
            return;
        }

        IsLocked = true;
        LockedAtUtc = nowUtc;
        UpdatedAtUtc = nowUtc;
    }

    public void Unlock(DateTimeOffset nowUtc)
    {
        if (!IsLocked)
        {
            return;
        }

        IsLocked = false;
        LockedAtUtc = null;
        UpdatedAtUtc = nowUtc;
    }

    public void UpdatePasswordHash(string newPasswordHash, DateTimeOffset nowUtc)
    {
        ValidatePasswordHash(newPasswordHash);

        PasswordHash = newPasswordHash;
        UpdatedAtUtc = nowUtc;
    }

    public void EnsureActive()
    {
        if (IsLocked)
        {
            throw new IdentityDomainException("User account is locked.");
        }
    }

    internal void UpdateAdminRole(ActorRole newRole, DateTimeOffset nowUtc)
    {
        if (Role == ActorRole.Student)
        {
            throw new IdentityDomainException("Cannot change a student account into an admin role.");
        }

        if (newRole is not (ActorRole.FacultyAdmin or ActorRole.SystemAdmin))
        {
            throw new IdentityDomainException("Admin accounts must have role FacultyAdmin or SystemAdmin.");
        }

        Role = newRole;
        UpdatedAtUtc = nowUtc;
    }

    private static UserAccount CreateCore(
        Guid id,
        string loginId,
        string fullName,
        ActorRole role,
        string passwordHash,
        DateTimeOffset nowUtc)
    {
        if (id == Guid.Empty)
        {
            throw new IdentityDomainException("User ID cannot be empty.");
        }

        if (!Enum.IsDefined(role))
        {
            throw new IdentityDomainException("Unsupported actor role.");
        }

        string normalizedLogin = NormalizeLoginId(loginId);
        string trimmedLogin = loginId.Trim();

        if (string.IsNullOrWhiteSpace(fullName))
        {
            throw new IdentityDomainException("Full name cannot be empty.");
        }

        string trimmedName = fullName.Trim();
        if (trimmedName.Length > IdentityConstants.FullNameMaxLength)
        {
            throw new IdentityDomainException($"Full name cannot exceed {IdentityConstants.FullNameMaxLength} characters.");
        }

        ValidatePasswordHash(passwordHash);

        return new UserAccount(
            id,
            trimmedLogin,
            normalizedLogin,
            trimmedName,
            role,
            passwordHash,
            nowUtc);
    }

    private static void ValidatePasswordHash(string passwordHash)
    {
        if (string.IsNullOrWhiteSpace(passwordHash))
        {
            throw new IdentityDomainException("Password hash cannot be empty.");
        }

        if (!passwordHash.StartsWith("$argon2id$", StringComparison.Ordinal))
        {
            throw new IdentityDomainException("Password hash must use Argon2id PHC format.");
        }
    }
}
