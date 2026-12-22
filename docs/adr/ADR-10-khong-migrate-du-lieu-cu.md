# ADR-10: Không migrate dữ liệu thật trong demo

- **Bối cảnh:** CTX-03, NFR-10, REQ-HIST-01; dữ liệu lịch sử thật không migrate theo SRC-13.
- **Phương án:** (A) seed dữ liệu giả, gồm kỳ cũ minh họa; (B) migrate hệ thống cũ; (C) nhập tay từng học kỳ thật.
- **Quyết định:** A. Không có dữ liệu thật trong đồ án. Seed cũ chỉ để demo UX, gắn nhãn synthetic; history thực được giữ từ các ghi danh CourseReg khi đóng kỳ.
- **Chứng minh:** (1) SV xem lịch sử demo: thấy kỳ synthetic; (2) kỳ mới đóng: enrollment cuối kỳ được giữ; (3) không có MSSV thật theo NFR-10. Migrate thật cần nguồn/consent/mapping chưa có; nhập tay sai/rò rỉ.
- **Giả định:** [Giả định] seed lịch sử giả phải được gắn nhãn rõ trong dữ liệu demo để không bị hiểu là bản ghi thật.
- **Sai khi:** cần lịch sử thật trước go-live; tín hiệu: yêu cầu import legacy/crosswalk MSSV.
- **Độ khó sửa:** vừa-rất khó; dữ liệu học vụ mapping và dedupe khó rollback.
- **Hệ quả:** không tạo migration legacy tự phát; nếu đổi, BA cung cấp mapping/source of truth và CR, migration dry-run + reconciliation.
- **Trạng thái:** đề xuất.
