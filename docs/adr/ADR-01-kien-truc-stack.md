# ADR-01: Ứng dụng web đơn khối có module

- **Bối cảnh:** CTX-01..03, REQ-UI-01, NFR-01..03, NFR-19; [Giả định] chưa có production SLA; NFR-08/13.
- **Phương án:** (A) C# ASP.NET Core Razor Pages modular monolith: một deploy, HTML server-rendered, ít runtime. (B) C# ASP.NET Core API + React SPA: UI tách nhưng thêm toolchain JS/API. (C) microservices: deploy độc lập nhưng thêm mạng, vận hành và consistency.
- **Quyết định:** NFR-A-01 yêu cầu C#. ASP.NET Core 10 / .NET 10 LTS + EF Core 10, Razor Pages, PostgreSQL 17. Một app process/deploy, C# ở UI handlers và domain; CSS responsive và JS tối thiểu. .NET 10 được hỗ trợ LTS đến 2028-11-14 ([Microsoft policy](https://dotnet.microsoft.com/en-us/platform/support/policy)); PostgreSQL 17 tới 2029 ([policy](https://www.postgresql.org/support/versioning/)).
- **Chứng minh:** (1) 50 người tranh chỗ: transaction DB kiểm soát; microservices cần coordinator/locking liên dịch vụ. (2) Admin lọc lớp: Razor UI gọi cùng policy service; người dùng thấy cùng quyền. (3) mobile QR: responsive HTML server-rendered không cần SPA; phương án B thêm build/deploy client riêng mà không giúp luật đăng ký.
- **Giả định:** [Giả định] Demo; một nhóm nhỏ; tải NFR tạm thời.
- **Sai khi:** Một module cần scale/triển khai riêng hoặc tải vượt spike; tín hiệu: release độc lập thường xuyên, p95 vượt mục tiêu sau tối ưu truy vấn.
- **Độ khó sửa:** vừa; module boundary cho phép tách sau, nhưng tách phân tán tốn công.
- **Hệ quả:** Không microservice, không logic nghiệp vụ trong Razor PageModel; domain service là nguồn luật; khóa NuGet/SDK bằng lock/central package management và pin container base image.
- **Trạng thái:** đề xuất.
