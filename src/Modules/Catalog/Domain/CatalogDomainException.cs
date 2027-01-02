namespace CourseReg.Modules.Catalog.Domain;

// Ngoại lệ nghiệp vụ tầng Domain của module Catalog, mang mã lỗi ổn định để tầng API ánh xạ sang ProblemDetails.
public sealed class CatalogDomainException : Exception
{
    public CatalogDomainException(string errorCode, string message)
        : base(message)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(errorCode);
        ErrorCode = errorCode.Trim();
    }

    public string ErrorCode { get; }
}
