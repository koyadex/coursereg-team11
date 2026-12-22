# ADR-07: Deploy container tối giản, không khóa nhà cung cấp

- **Bối cảnh:** CTX-06, NFR-06, NFR-19, REQ-UI-01; [Giả định] chưa có yêu cầu nhà cung cấp hosting.
- **Phương án:** (A) Docker Compose demo + Linux container deployment; (B) Kubernetes; (C) cài tay trên một máy.
- **Quyết định:** Docker Container bắt buộc. A: Docker Compose cho dev/demo với ASP.NET Core web (gồm Razor Pages + REST API/Swagger) + PostgreSQL có healthcheck và persistent volume; `docker compose up` tự chạy EF Core migration và seed dữ liệu mẫu thực tế, idempotent (≥3 Khoa/Ngành, ≥5 học phần/lớp, ≥10 Sinh viên) khi khởi động trong môi trường dev/demo để hệ thống chạy ngay không cần bước thủ công. Deploy production dùng immutable app image sau reverse proxy HTTPS với bước migration có kiểm soát; secrets bằng env/secret store, không bake vào image. Provider chưa chọn vì chưa có ngân sách/host requirement.
- **Chứng minh:** (1) nhóm chạy demo giống nhau trong lab: Compose dựng cùng topology; (2) người xác minh QR dùng điện thoại trong mạng nội bộ; (3) restart web không mất DB. Kubernetes/cài tay tăng vận hành hoặc sai lệch mà không tạo lợi ích theo tải demo.
- **Giả định:** [Giả định] một instance DB đáp ứng demo.
- **Sai khi:** SLA/scale/hosting compliance trường xuất hiện; tín hiệu: không có persistent volume/TLS hoặc p95 không đạt.
- **Độ khó sửa:** dễ-vừa; container image portable, cấu hình deployment cần viết lại.
- **Hệ quả:** multi-stage Dockerfile, non-root runtime, health/readiness endpoint và Docker Compose healthcheck (`depends_on: condition: service_healthy`), startup migration/seed idempotent cho demo/dev, migration runbook cho production, image scan trong CI; HTTPS bắt buộc khi ngoài local.
- **Trạng thái:** đề xuất.
