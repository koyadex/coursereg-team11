using System.Data.Common;

namespace CourseReg.Contracts.Common;

// Cho phép module khác tham gia transaction đang mở của ITransactionScope; nơi hiện thực ITransactionScope phải cung cấp cổng này.
public interface IDbTransactionAccessor
{
    // Trả về null khi không có transaction nào đang hoạt động.
    DbTransaction? Current { get; }
}
