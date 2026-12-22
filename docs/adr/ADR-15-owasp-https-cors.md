# ADR-15: OWASP ASVS 5.0 Level 2, enforced HTTPS and restrictive CORS

- **Bối cảnh:** NFR-17/SRC-16, NFR-20; NFR-08/09; REQ-UI-01, REQ-QR-01, NFR-19. Access JWT và refresh token được gửi bằng cookie theo ADR-05.
- **Phương án:** (A) chỉ checklist OWASP Top 10; (B) OWASP ASVS 5.0 Level 2 + Top 10:2025 review và evidence map; (C) không định lượng “OWASP compliant”. Với HTTPS/CORS: allow mọi origin bằng `*`, hoặc same-origin/exact allowlist.
- **Quyết định:** NFR-17 yêu cầu ASVS 5.0 Level 2, rà soát Top 10:2025 và không còn finding Critical/High chưa xử lý. QA lập ma trận requirement→code/config/test. HTTPS phải được kiểm tra trong môi trường demo/lab; HTTP được chuyển sang HTTPS, HSTS và secure cookies bật khi chạy qua TLS. CORS production same-origin; origin allowlist exact cho môi trường cần khác origin, không wildcard, không phản chiếu Origin tùy tiện, không cho credentials với `*`. CSRF vẫn bắt buộc cho cookie-auth mutations, gồm login, refresh và logout; cookie access/refresh theo ADR-05 phải giữ `HttpOnly`, `Secure` và `SameSite=Strict`.
- **Chứng minh:** (1) Sinh viên đăng nhập qua HTTPS: cookie không gửi qua HTTP và phiên làm việc an toàn; (2) website ngoài allowlist không đọc response, cookie-auth mutation/refresh vẫn qua CSRF; (3) QR public same-origin hoạt động không cần CORS rộng. Top 10 là danh mục rà soát, ASVS là cơ sở kiểm chứng; đây không phải chứng nhận OWASP bên thứ ba.
- **Giả định:** [Giả định] mạng lab có thể cung cấp TLS/proxy phù hợp cho bài kiểm tra HTTPS; chưa có tên miền/certificate requirement riêng.
- **Sai khi:** trường yêu cầu ASVS Level 3, PCI, FIPS hoặc pentest chứng nhận; tín hiệu: procurement/security contract có mức cao hơn.
- **Độ khó sửa:** vừa; TLS/CORS cấu hình dễ, ASVS evidence và remediation có thể tốn công.
- **Hệ quả:** CI/security review phải giữ ASVS evidence matrix; finding Critical/High chưa xử lý chặn bàn giao. Mọi ngoại lệ khác phải có owner/lý do/chấp nhận rủi ro; QA test CORS allow/deny, HTTPS redirect/HSTS/cookies, CSRF và headers. Top 10:2025 [OWASP](https://top10.owasp.org/) là checklist rà soát, [ASVS 5.0](https://asvs.owasp.org/) là basis verification.
- **Trạng thái:** đề xuất.
