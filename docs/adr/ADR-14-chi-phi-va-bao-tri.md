# ADR-14: Giảm dịch vụ vận hành và chọn công nghệ dễ bảo trì

- **Bối cảnh:** NFR-10, NFR-19; [Giả định] chưa có ngân sách hosting/production SLA; toàn bộ NFR và yêu cầu phát triển và kiểm thử của nhóm.
- **Phương án:** (A) ASP.NET Core/PostgreSQL/Razor Pages một deploy; (B) managed Kubernetes, Redis, broker, microservices; (C) framework ít phổ biến/tự viết ORM.
- **Quyết định:** dùng C# và Docker. A. Không cam kết mức tiền vì host chưa chọn; thành phần chạy thường trực tối thiểu web + DB. Ưu tiên .NET/EF Core docs công khai, migrations, standard HTTP, C# typing và NuGet lock.
- **Chứng minh:** (1) nhóm demo dựng local bằng Docker Compose; (2) bug đăng ký xem trace/log trong một process và DB; (3) UI mobile phát hành cùng app C#. B tăng phí/skill vận hành; C làm thành viên khó tìm tài liệu và sửa an toàn.
- **Giả định:** [Giả định] không có yêu cầu cloud/giấy phép enterprise; hạ tầng demo chi phí thấp do nhóm quản.
- **Sai khi:** cần uptime/capacity production hoặc nền tảng trường chỉ cho phép cloud cụ thể; tín hiệu: request SLA/procurement/security.
- **Độ khó sửa:** dễ-vừa; container hóa portability, nhưng provider integration có thể thêm.
- **Hệ quả:** không thêm dịch vụ trả phí mà không có yêu cầu; NuGet dependency cần được rà soát phiên bản, hỗ trợ, giấy phép và bảo mật; runbook phải ghi rõ quy trình vận hành.
- **Trạng thái:** đề xuất.
