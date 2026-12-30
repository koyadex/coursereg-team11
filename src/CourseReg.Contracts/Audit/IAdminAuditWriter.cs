namespace CourseReg.Contracts.Audit;

// Cổng ghi nhật ký audit Admin append-only theo ADR-09; không dùng để ghi lịch sử đăng ký/hủy thành công của Sinh viên.
public interface IAdminAuditWriter
{
    // Ghi audit thành công trong cùng transaction hiện hành của mutation Admin; ném lỗi nếu không có transaction đang mở.
    Task WriteCommittedAdminActionAsync(
        AdminAuditEntry entry,
        CancellationToken cancellationToken = default);

    // Ghi audit thất bại trong transaction riêng độc lập sau khi mutation chính đã rollback.
    // Không nhận CancellationToken để request bị hủy không làm mất bản ghi; việc ghi có timeout nội bộ.
    Task WriteFailedAdminActionAsync(AdminAuditEntry entry);
}
