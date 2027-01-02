namespace CourseReg.Contracts.Catalog;

// Loại phạm vi áp dụng của học phần mở trong kỳ (hợp đồng công khai, tách biệt Domain).
public enum CatalogScopeKind
{
    University = 1,
    Faculty = 2,
    Major = 3
}

// Trạng thái lô nạp gói dữ liệu L2 (staging/active/rejected) theo ADR-06.
public enum CatalogBatchStatus
{
    Staged = 1,
    Active = 2,
    Rejected = 3
}

// Định dạng gói L2 vật lý được L2BundleReader hỗ trợ.
public enum L2BundleFormat
{
    Json = 1,
    Csv = 2
}
