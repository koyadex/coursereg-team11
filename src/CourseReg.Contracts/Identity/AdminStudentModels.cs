namespace CourseReg.Contracts.Identity;

// Thông tin hiển thị tối thiểu của tài khoản Sinh viên trên A-04; không chứa Khoa/Ngành/Khóa, mật khẩu, lịch sử, điểm hay ghi danh.
public sealed record StudentAccountListItem(
    Guid StudentId,
    string StudentCode,
    string FullName,
    bool IsLocked);

// Kết quả phân trang danh sách tài khoản Sinh viên trong phạm vi quyền của Admin.
public sealed record PagedStudentResult(
    IReadOnlyList<StudentAccountListItem> Items,
    int TotalCount,
    int Page,
    int PageSize);

// Dữ liệu đầu vào cập nhật trạng thái khóa; dùng bool? để phát hiện trường JSON bị thiếu và trả về lỗi 400.
public sealed record SetStudentLockRequest(bool? IsLocked);
