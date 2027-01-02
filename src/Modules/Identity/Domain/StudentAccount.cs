using CourseReg.Contracts.Common;

namespace CourseReg.Modules.Identity.Domain;

// Hồ sơ Sinh viên trong module Identity; các mã FacultyId/MajorId/CohortId là Guid độc lập, không tạo FK sang Catalog.
public sealed class StudentAccount
{
    private StudentAccount()
    {
        StudentCode = string.Empty;
        UserAccount = null!;
    }

    private StudentAccount(
        UserAccount userAccount,
        string studentCode,
        Guid facultyId,
        Guid majorId,
        Guid cohortId)
    {
        Id = userAccount.Id;
        UserAccount = userAccount;
        StudentCode = studentCode;
        FacultyId = facultyId;
        MajorId = majorId;
        CohortId = cohortId;
    }

    public Guid Id { get; private set; }

    public string StudentCode { get; private set; }

    public Guid FacultyId { get; private set; }

    public Guid MajorId { get; private set; }

    public Guid CohortId { get; private set; }

    public UserAccount UserAccount { get; private set; }

    public bool IsLocked => UserAccount.IsLocked;

    public static StudentAccount Create(
        UserAccount userAccount,
        string studentCode,
        Guid facultyId,
        Guid majorId,
        Guid cohortId)
    {
        ArgumentNullException.ThrowIfNull(userAccount);

        if (userAccount.Role != ActorRole.Student)
        {
            throw new IdentityDomainException("Student account must be linked to a user with role Student.");
        }

        string normalizedStudentCode = UserAccount.NormalizeLoginId(studentCode);
        if (!string.Equals(normalizedStudentCode, userAccount.NormalizedLoginId, StringComparison.Ordinal))
        {
            throw new IdentityDomainException("Student code must match the linked user login ID.");
        }

        if (facultyId == Guid.Empty)
        {
            throw new IdentityDomainException("Faculty ID cannot be empty.");
        }

        if (majorId == Guid.Empty)
        {
            throw new IdentityDomainException("Major ID cannot be empty.");
        }

        if (cohortId == Guid.Empty)
        {
            throw new IdentityDomainException("Cohort ID cannot be empty.");
        }

        return new StudentAccount(userAccount, studentCode.Trim(), facultyId, majorId, cohortId);
    }

    public void Lock(DateTimeOffset nowUtc) => UserAccount.Lock(nowUtc);

    public void Unlock(DateTimeOffset nowUtc) => UserAccount.Unlock(nowUtc);

    public void EnsureActive() => UserAccount.EnsureActive();
}
