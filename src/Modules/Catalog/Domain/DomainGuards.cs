namespace CourseReg.Modules.Catalog.Domain;

// Hàm kiểm tra đầu vào dùng nội bộ tầng Domain của Catalog để giữ invariant thống nhất.
internal static class DomainGuards
{
    public static Guid EnsureNonEmptyId(Guid id, string paramName)
    {
        if (id == Guid.Empty)
        {
            throw new CatalogDomainException(
                CatalogErrorCodes.InvalidIdentifier,
                $"{paramName} cannot be empty.");
        }

        return id;
    }

    public static string EnsureCode(string value, string paramName, int maxLength)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new CatalogDomainException(
                CatalogErrorCodes.InvalidCode,
                $"{paramName} cannot be empty or whitespace.");
        }

        string normalized = value.Trim().ToUpperInvariant();
        if (normalized.Length > maxLength)
        {
            throw new CatalogDomainException(
                CatalogErrorCodes.InvalidCode,
                $"{paramName} cannot exceed {maxLength} characters.");
        }

        return normalized;
    }

    public static string EnsureName(string value, string paramName, int maxLength)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new CatalogDomainException(
                CatalogErrorCodes.InvalidName,
                $"{paramName} cannot be empty or whitespace.");
        }

        string normalized = value.Trim();
        if (normalized.Length > maxLength)
        {
            throw new CatalogDomainException(
                CatalogErrorCodes.InvalidName,
                $"{paramName} cannot exceed {maxLength} characters.");
        }

        return normalized;
    }

    public static DateTimeOffset ToUtc(DateTimeOffset timestamp) => timestamp.ToUniversalTime();
}
