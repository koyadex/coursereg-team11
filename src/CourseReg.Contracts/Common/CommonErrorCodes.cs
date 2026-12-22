namespace CourseReg.Contracts.Common;

// Các mã lỗi kỹ thuật và phân quyền dùng chung; mã lỗi nghiệp vụ cụ thể thuộc từng module sở hữu.
public static class CommonErrorCodes
{
    public const string UnexpectedError = "UnexpectedError";
    public const string InvalidInput = "InvalidInput";
    public const string Unauthorized = "Unauthorized";
    public const string Forbidden = "Forbidden";
    public const string NotFound = "NotFound";
}
