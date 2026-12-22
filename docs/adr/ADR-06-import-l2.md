# ADR-06: Nạp L2 theo gói đã validate và staging

- **Bối cảnh:** CTX-02/03, REQ-DATA-01..06, AC-DATA-13; [Giả định] ASM-08.
- **Phương án:** (A) versioned CSV/JSON bundle qua management command + staging report + atomic activate; (B) nhập từng màn hình; (C) đồng bộ realtime API.
- **Quyết định:** A. Chốt physical format ở Developer Specification; manifest nêu school year/term/source version/checksum. Validate FK, phạm vi, lịch nhiều buổi, tiên quyết, giá, mã trùng; chỉ activate trọn gói khi sạch. Import lại cùng version idempotent; dữ liệu được hệ thống tạo không bị ghi đè. Dữ liệu kỳ đang chạy đóng băng; chỉ áp dụng gói mới cho kỳ/lần vận hành sau.
- **Chứng minh:** (1) thiếu giá/phạm vi: Admin thấy lỗi và không mở kỳ (SCN-11); (2) dataset đúng: đợt dùng một bộ nhất quán; (3) import lỗi nửa file: không có học kỳ trộn cũ/mới. Realtime trái phạm vi; form từng dòng tăng lỗi và công sức.
- **Giả định:** [Giả định] L2 xuất được gói dữ liệu; định dạng và cách truyền dữ liệu chưa được xác nhận ở mức BA (ASM-08).
- **Sai khi:** L2 chỉ cấp API hoặc dữ liệu thay đổi giữa đợt; tín hiệu: import thủ công thường xuyên/ghi danh không khớp nguồn.
- **Độ khó sửa:** vừa; adapter import cô lập, semantics cần BA.
- **Hệ quả:** không CRUD trường nguồn; validation report có mã dòng; không activate partial; giữ provenance/version/checksum.
- **Trạng thái:** đề xuất.
