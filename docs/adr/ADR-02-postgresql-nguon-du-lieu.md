# ADR-02: PostgreSQL là nguồn dữ liệu chuẩn

- **Bối cảnh:** REQ-REG-01..03, REQ-CREDIT-01, CAP-01, HIST-01, FAIL-01; NFR-05/08.
- **Phương án:** (A) PostgreSQL quan hệ, constraint/transaction/row lock; (B) SQLite đơn giản cho demo nhưng khóa ghi toàn DB hạn chế tranh chấp và production path khác; (C) NoSQL linh hoạt nhưng quan hệ/uniqueness nghiệp vụ phức tạp hơn.
- **Quyết định:** A, PostgreSQL 17. Học kỳ là niên khóa + term code; enrollment có unique active identity theo student/term/course và trạng thái; snapshot cuối kỳ giữ lớp hiệu lực. L2 entities được đánh dấu read-only ở lớp service.
- **Chứng minh:** (1) chỗ cuối: constraint + transaction không vượt capacity; (2) cùng môn/lịch: transaction đọc cùng nguồn chuẩn trước commit; (3) hạn mức: số tín chỉ lớp và enrollment hiện hành cùng học kỳ đọc từ PostgreSQL dưới student lock, nên hai request không thể cùng dùng một tổng cũ; (4) đóng kỳ: enrollment cuối cùng được giữ và chỉ đọc. SQLite/NoSQL cần tự chế concurrency/constraint, người dùng sẽ gặp tăng lỗi hoặc trạng thái trùng.
- **Giả định:** [Giả định] 1.000 SV/200 lớp demo, dataset một kỳ ổn định.
- **Sai khi:** cần phân vùng cực lớn/ghi toàn cầu hoặc dataset L2 đổi khi kỳ đang chạy; tín hiệu: lock contention hay import phá liên kết.
- **Độ khó sửa:** vừa; schema relational migration rõ, chuyển DB có chi phí.
- **Hệ quả:** FK, unique/check constraint; migration versioned; chỉ PostgreSQL là DB triển khai được hỗ trợ; không dùng cache làm nguồn thật; tổng tín chỉ ghi danh hiện hành được đọc từ nguồn DB chuẩn trong transaction registration theo ADR-03.
- **Trạng thái:** đề xuất.
