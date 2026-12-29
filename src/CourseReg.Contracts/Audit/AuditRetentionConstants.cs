namespace CourseReg.Contracts.Audit;

// Hằng số chính sách lưu giữ nhật ký audit Admin và log lỗi vận hành theo NFR-07 / ADR-09.
public static class AuditRetentionConstants
{
    public const int DefaultRetentionDays = 90;
}
