namespace CourseReg.Contracts.Common;

// Mất kết nối khi đang commit: dữ liệu có thể đã được lưu, nên caller không được ghi nhận thao tác là thất bại chắc chắn.
public sealed class TransactionOutcomeUnknownException : Exception
{
    public TransactionOutcomeUnknownException(Exception innerException)
        : base("The transaction commit outcome is unknown because the commit was not acknowledged.", innerException)
    {
    }
}
