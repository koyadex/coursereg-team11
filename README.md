# CourseReg

[![CI](https://github.com/koyadex/coursereg-team11/actions/workflows/ci.yml/badge.svg)](https://github.com/koyadex/coursereg-team11/actions/workflows/ci.yml)

CourseReg là hệ thống đăng ký học phần trong phạm vi đồ án. Kiến trúc là modular monolith trên .NET 10 LTS + PostgreSQL 17, tổ chức 4 lớp Clean Architecture bên trong từng module, gồm cả giao diện Razor Pages tiếng Việt và lớp JSON REST API kèm OpenAPI/Swagger UI. Tài liệu dự án hiện hành nằm trong [`docs/`](docs/README.md).

## Tài liệu

- [Yêu cầu nghiệp vụ](docs/01-requirements.md)
- [Kiến trúc](docs/02-architecture.md)
- [Thiết kế, sơ đồ lớp và phân công task](docs/03-design.md)
- [Quyết định kiến trúc (ADR)](docs/adr/)
- [Quy ước đóng góp](docs/CONTRIBUTING.md)

## Công nghệ chính và kiểm chứng

- **Backend & Web:** .NET 10 LTS, ASP.NET Core (Razor Pages + Controller-based REST API + Swagger UI + `ProblemDetails`), EF Core 10, PostgreSQL 17.
- **Bảo mật:** Argon2id (`MemorySize=65536 KiB`, `Iterations=3`, `DegreeOfParallelism=2`), JWT access (15 phút) + refresh token xoay vòng có replay detection, QR ký HMAC kèm `version` và hạn hiệu lực `exp`.
- **Kiểm thử & CI:** `xUnit`, `Moq`, `WebApplicationFactory`, `Coverlet` (mục tiêu độ bao phủ ≥ 50%), GitHub Actions chạy restore/format/build/test/coverage và quét lỗ hổng NuGet.
- **Triển khai:** Docker multi-stage build + `docker compose up` (PostgreSQL có healthcheck, tự động migrate và seed dữ liệu mẫu ở dev/demo — triển khai trong `TASK-03`).

Đóng góp mã nguồn qua branch riêng và pull request về `main`; không commit trực tiếp lên `main`.
