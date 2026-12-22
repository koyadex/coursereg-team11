# ADR-04: Không có xử lý nền trong baseline

- **Bối cảnh:** CTX-02/03, REQ-DATA-01, REQ-QR-01, NFR-01..03.
- **Phương án:** (A) xử lý request đồng bộ và command import rõ ràng; (B) Redis/Celery worker cho mọi mutation; (C) broker/event-driven.
- **Quyết định:** A. Đăng ký/hủy cần kết quả ngay; import demo do Admin/ops chạy riêng có staging, PDF/QR tạo theo request ở quy mô nhỏ. Không có công việc nền bắt buộc.
- **Chứng minh:** (1) đăng ký: người dùng nhận ngay thành công/từ chối; queue có thể trả trạng thái chờ trái REQ-FAIL-01. (2) QR: trả dữ liệu hiện tại lúc quét. (3) nạp L2: operator thấy validation report trước activate. Các lựa chọn khác thêm bước và failure modes mà không có yêu cầu.
- **Giả định:** [Giả định] import/PDF không lớn đến mức vượt request budget.
- **Sai khi:** tạo PDF/import thường xuyên vượt 5 giây hoặc cần retry độc lập; tín hiệu: timeout/spool tăng.
- **Độ khó sửa:** dễ-vừa; đưa riêng tác vụ nặng vào worker qua interface.
- **Hệ quả:** không thêm broker; tác vụ nền tương lai phải có trạng thái/idempotency và quyết định riêng.
- **Trạng thái:** đề xuất.
