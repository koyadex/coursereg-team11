# ADR-09: Audit Admin riêng, log vận hành tối thiểu

- **Bối cảnh:** REQ-AUDIT-01, NFR-07; NFR-09; REQ-HIST-01.
- **Phương án:** (A) bảng audit append-only + structured application logs, retention job; (B) log mọi request/payload; (C) chỉ stdout không có audit.
- **Quyết định:** A. Audit Admin ghi actor, time UTC, action, target ID, outcome, request correlation ID; bảng audit không cho sửa qua UI. Audit thành công commit cùng mutation Admin. Audit thất bại được ghi sau rollback trong transaction riêng để không mất log cùng lỗi. Lỗi vận hành structured logs không có payload/token/password. Retention 90 ngày theo NFR-07. Không audit từng enroll/un-enroll thành công; lịch sử chốt kỳ là dữ liệu nghiệp vụ riêng.
- **Chứng minh:** (1) Admin khóa lớp: truy actor/thời điểm/kết quả; (2) lỗi server: tìm bằng correlation ID, không phải dữ liệu cá nhân; (3) lịch sử kỳ cũ tồn tại dù log hết hạn. Payload logging làm lộ PII, stdout-only không đáp ứng audit.
- **Giả định:** NFR-07 fixes retention at 90 days. Nhóm dự án vận hành demo theo NFR-19; vị trí lưu log được chốt trong runbook.
- **Sai khi:** điều tra cần audit SV hoặc thời hạn khác; tín hiệu: sự cố không thể tái dựng, yêu cầu compliance.
- **Độ khó sửa:** vừa; schema audit mở rộng được nhưng dữ liệu quá khứ không thể tạo lại.
- **Hệ quả:** audit thành công cùng transaction mutation Admin; audit thất bại ghi độc lập sau rollback; log redaction; retention không áp dụng enrollment history.
- **Trạng thái:** đề xuất.
