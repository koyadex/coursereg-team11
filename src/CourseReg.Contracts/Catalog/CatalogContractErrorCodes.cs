namespace CourseReg.Contracts.Catalog;

// Mã lỗi công khai ổn định của MOD-002 Catalog theo DOC-DESIGN-001.
public static class CatalogContractErrorCodes
{
    public const string BundleInvalid = "Catalog.BundleInvalid";
    public const string VersionConflict = "Catalog.VersionConflict";
    public const string DatasetFrozen = "Catalog.DatasetFrozen";
    public const string NotFound = "Catalog.NotFound";
    public const string BatchNotFound = "Catalog.BatchNotFound";
    public const string BatchAlreadyActivated = "Catalog.BatchAlreadyActivated";
    public const string BatchRejected = "Catalog.BatchRejected";
    public const string InvalidCriteria = "Catalog.InvalidCriteria";
}

// Khóa thông điệp chuẩn để lớp Web/API ánh xạ sang tiếng Việt hoặc ProblemDetails (RFC 9457).
public static class CatalogMessageKeys
{
    public const string BundleInvalid = "catalog.bundle_invalid";
    public const string VersionConflict = "catalog.version_conflict";
    public const string DatasetFrozen = "catalog.dataset_frozen";
    public const string NotFound = "catalog.not_found";
    public const string BatchNotFound = "catalog.batch_not_found";
    public const string BatchAlreadyActivated = "catalog.batch_already_activated";
    public const string BatchRejected = "catalog.batch_rejected";
    public const string InvalidCriteria = "catalog.invalid_criteria";
}
