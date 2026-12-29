# Docker Compose cho CourseReg (`TASK-03`)

Cấu hình phát triển/demo gồm 2 service tối giản:
- **`db`**: PostgreSQL 17, lưu dữ liệu bền qua named volume `pgdata`, chỉ bind `127.0.0.1:5432`.
- **`web`**: ASP.NET Core 10 (`CourseReg.Web`), build multi-stage non-root, lắng nghe HTTP `8080`, healthcheck gọi `/health/ready`.

## 1. Khởi chạy nhanh

Chạy từ thư mục gốc repository:

```powershell
# Tạo file biến môi trường local (KHÔNG commit file .env)
Copy-Item ops/compose/.env.example ops/compose/.env

# Kiểm tra cú pháp compose
docker compose --env-file ops/compose/.env -f ops/compose/docker-compose.yml config --quiet

# Build image và khởi động stack
docker compose --env-file ops/compose/.env -f ops/compose/docker-compose.yml up --build -d

# Xem trạng thái healthcheck của db và web
docker compose --env-file ops/compose/.env -f ops/compose/docker-compose.yml ps
```

Mở ứng dụng tại `http://localhost:8080` (hoặc port `WEB_PORT` trong `.env`).

## 2. Các lệnh thường dùng

```powershell
# Xem log trực tiếp
docker compose --env-file ops/compose/.env -f ops/compose/docker-compose.yml logs -f

# Kiểm tra endpoint health
curl.exe -i http://localhost:8080/health/live
curl.exe -i http://localhost:8080/health/ready

# Kiểm tra container web chạy user non-root
docker compose --env-file ops/compose/.env -f ops/compose/docker-compose.yml exec web id

# Khởi động lại web (không mất dữ liệu PostgreSQL)
docker compose --env-file ops/compose/.env -f ops/compose/docker-compose.yml restart web

# Dừng stack (giữ lại volume dữ liệu)
docker compose --env-file ops/compose/.env -f ops/compose/docker-compose.yml down

# Dừng và XÓA SẠCH dữ liệu DB để test lại từ đầu
docker compose --env-file ops/compose/.env -f ops/compose/docker-compose.yml down -v
```

## 3. Kết nối PostgreSQL khi debug từ Visual Studio / DBeaver

- **Host:** `127.0.0.1`
- **Port:** `5432` (hoặc giá trị `POSTGRES_PORT` trong `.env`)
- **Database / Username / Password:** khớp giá trị trong `ops/compose/.env`

Chỉ cần bật riêng database nếu muốn chạy/debug `CourseReg.Web` trực tiếp trên máy:

```powershell
docker compose --env-file ops/compose/.env -f ops/compose/docker-compose.yml up -d db
```

## 4. Lưu ý phối hợp và bước tiếp theo

- **EF Core migration & seed dữ liệu mẫu:** Hiện tại repo chưa có `DbContext`/entity của `Identity`, `Catalog`, `Registration` (`TASK-02`, `TASK-04`, `TASK-08`). `TASK-03` không tạo bảng/entity giả lấn sang module khác. Compose đã truyền sẵn `ConnectionStrings__Default` và `ASPNETCORE_ENVIRONMENT=Development`; khi các module merge `DbContext`, cần phối hợp với Mảng 1 (`Program.cs`) để nối bước `Database.MigrateAsync()` và seed idempotent (≥3 Khoa/Ngành, ≥5 học phần/lớp, ≥10 SV) khi khởi động dev/demo.
- **HTTPS / CORS (`ADR-07`, `ADR-15`):** Bản Compose dev/demo này chạy HTTP `8080`. Môi trường nghiệm thu/lab sẽ đặt reverse proxy HTTPS (HSTS + Secure cookies) phía trước. Không truyền `Cors__AllowedOrigins__0` rỗng vì `Program.cs` từ chối origin rỗng hoặc wildcard `*`.
- **Ghim phiên bản SDK:** `DOTNET_SDK_TAG` mặc định `10.0.405` để khớp `global.json` (`rollForward: latestPatch`). Nếu `global.json` đổi version, cập nhật tương ứng trong `Dockerfile` và `.env.example`.
- **Bảo mật:** Không đưa secret, private key JWT/HMAC hoặc file `.env` thật vào image hay Git.
