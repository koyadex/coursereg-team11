namespace CourseReg.Contracts.Identity;

// Trạng thái truy cập hiện hành của tài khoản Sinh viên trả về qua cổng nội bộ cho các module khác.
public enum StudentAccessStatus
{
    Active = 1,
    Locked = 2,
    NotFound = 3
}
