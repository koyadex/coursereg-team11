# ADR-11: Kiểm thử luật nghiệp vụ ở service và PostgreSQL thật

- **Bối cảnh:** AC-REG/CAP/CREDIT/FAIL, SCN-01..18; NFR-04/20; NFR-05/08/13.
- **Phương án:** (A) unit + integration PostgreSQL + API/UI acceptance; (B) unit mock DB; (C) chỉ manual demo.
- **Quyết định:** A. Unit test policy/calculation; integration test constraints/transaction/import với PostgreSQL giống deploy; browser acceptance cho roles và SCN-01..18; race test thật. Kiểm thử hạn mức gồm đúng 20 được chấp nhận, vượt 20 bị từ chối, hủy làm giảm tổng, học lực không đổi quyết định, và hai đăng ký cùng Sinh viên không cộng dồn vượt 20. Auth acceptance kiểm tra phát JWT/refresh, JWT expiry, refresh rotation/idle+absolute expiry, replay family revoke, logout/account-lock/password-change revoke, current role/scope check, cookie flags và CSRF. Test riêng QR token rotation/retry/no-op/invalid generic response; CORS origin allow/deny, HTTPS/HSTS, Argon2id persistence+verify/rehash. CI chạy migration/test, dependency scan và OWASP ASVS 5.0 Level 2 evidence matrix. Rehearsal full-stack restore là acceptance evidence NFR-06/18.
- **Chứng minh:** (1) tranh chỗ cuối và quota race không tái hiện tin cậy với mock; (2) Admin Khoa không xem dữ liệu khác Khoa cần request integration; (3) QR cũ/giả phải chỉ nhận thông báo chung, còn retry/no-op phải giữ QR mới nhất; (4) token lifecycle và revoke cần kiểm tra qua luồng xác thực thực; (5) full-host restore cần đo thời gian thật. Manual-only không ngăn regression.
- **Giả định:** [Giả định] nhóm có thể chạy PostgreSQL CI; công cụ browser phổ biến.
- **Sai khi:** pipeline quá chậm khiến bị bỏ qua; tín hiệu: flaky race tests hoặc CI trên SQLite.
- **Độ khó sửa:** dễ; test layering có thể điều chỉnh.
- **Hệ quả:** không dùng SQLite thay PostgreSQL cho concurrency acceptance; QA map AC/SCN và applicable ASVS controls tới test case; không pass khi race capacity/quota, authorization, token lifecycle hoặc security acceptance evidence thiếu.
- **Trạng thái:** đề xuất.
