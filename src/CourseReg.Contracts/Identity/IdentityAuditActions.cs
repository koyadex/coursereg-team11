namespace CourseReg.Contracts.Identity;

// Hằng số action và target type ghi vào nhật ký audit Admin khi khóa/mở khóa tài khoản Sinh viên.
public static class IdentityAuditActions
{
    public const string LockStudent = "StudentAccount.Lock";
    public const string UnlockStudent = "StudentAccount.Unlock";
    public const string TargetTypeStudentAccount = "StudentAccount";
}
