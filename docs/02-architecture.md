# CourseReg — Kiến trúc hệ thống

**Nguồn chuẩn:** `docs/01-requirements.md` DOC-BA-001 v1.10.

**Trạng thái:** Đề xuất kiến trúc để Design/Dev/QA thực hiện; lựa chọn công nghệ không cần khách hàng duyệt. Mọi điều chưa được baseline xác nhận giữ nhãn [Giả định].

**Cập nhật theo baseline:** DOC-BA-001 v1.10 gồm các ràng buộc C#, Docker Container, Argon2id (`m=65536 KiB, t=3, p=2`), OWASP, HTTPS/CORS, JWT kèm refresh token (song song Bearer header cho REST API/Swagger và cookie HttpOnly cho Razor Pages), hạn mức chung 20 tín chỉ/học kỳ, và mã QR ký HMAC kèm cả `version` lẫn hạn sử dụng `exp` (mặc định 30 ngày, không vượt thời điểm đóng học kỳ). NFR-A-01..05 dưới đây là mã truy vết kiến trúc tương ứng với NFR-14..17 và NFR-20.

## Bước 1 — Hiểu hệ thống và xếp hạng NFR

- CourseReg là demo đăng ký học phần L3, dùng bộ dữ liệu giả đã chuẩn bị từ L2, không kết nối L2 trực tiếp trong lúc chạy (CTX-01..03, NFR-10).
- Sinh viên đăng ký/hủy trong đợt theo nhóm Ngành + Khóa, điều kiện môn, tiên quyết, lịch và sức chứa; Admin cấu hình đợt và khóa/mở lớp/tài khoản (REQ-REG-01, ROLE-01..03).
- Mỗi Sinh viên được ghi danh hiện hành tối đa 20 tín chỉ trong từng học kỳ, không phụ thuộc học lực; hủy lớp làm giảm tổng tín chỉ (REQ-CREDIT-01).
- Mỗi học kỳ được nhận diện bằng niên khóa + HK1/HK2; đóng học kỳ làm dữ liệu chỉ đọc và chốt các lớp còn hiệu lực thành lịch sử (REQ-TERM-01, REQ-HIST-01).
- Hệ thống có frontend web responsive tiếng Việt (Razor Pages) cho Sinh viên, Admin và người xác minh QR, đồng thời cung cấp lớp JSON REST API mỏng (`/api/**`) kèm Swagger UI và lỗi `ProblemDetails` (RFC 9457) dùng chung cùng tầng use case nghiệp vụ. QR đang hiệu lực và còn hạn chỉ cho xem danh sách ghi danh hiện hành, không có tìm kiếm MSSV và không hiện học phí. Mỗi thay đổi danh sách làm QR cũ mất hiệu lực và tạo QR mới (REQ-QR-01, REQ-UI-01).
- Dữ liệu học vụ/giá từ L2 là đầu vào chỉ đọc; CourseReg chỉ thay trạng thái vận hành do mình sở hữu (REQ-DATA-01..06).
- Các quy tắc đăng ký phải được thực thi phía máy chủ trong một giao dịch; giao diện chỉ trình bày kết quả, không tự quyết định điều kiện.
- Đây là bản demo dùng dữ liệu giả, do nhóm dự án vận hành trong mạng nội bộ/lab (NFR-10, NFR-19). [Giả định] Chưa có SLA production hoặc ngân sách hosting được nêu (CTX-06).

### Thứ hạng NFR định hướng kiến trúc

| Hạng | NFR | Nguồn và cách áp dụng |
|---|---|---|
| 1 | Ghi danh không vượt sức chứa; tranh chỗ cuối tối đa một thành công | NFR-04: bất biến bắt buộc, không phụ thuộc mục tiêu tải |
| 2 | Xác nhận đăng ký/hủy không mất dữ liệu; lỗi không để trạng thái nửa chừng | NFR-05, REQ-FAIL-01; giao dịch DB là ranh giới commit |
| 3 | Bảo mật ứng dụng đạt OWASP ASVS L2; không lộ dữ liệu sai người; HTTPS/CORS đạt | NFR-08/17, ROLE-01..07; quyền server-side và evidence matrix |
| 4 | Xác thực đã đăng nhập dùng JWT và refresh token; quyền hiện hành vẫn được kiểm tra phía máy chủ | NFR-20, NFR-08, ROLE-01..08; vòng đời token và kiểm tra session trong ADR-05 |
| 5 | Ghi danh không vượt hạn mức 20 tín chỉ cho cùng Sinh viên/học kỳ, kể cả khi yêu cầu đến đồng thời | REQ-CREDIT-01; khóa Sinh viên và đánh giá policy trong transaction theo ADR-03 |
| 6 | Khôi phục trong 30 phút, mất dữ liệu tối đa 24 giờ khi mất toàn host | NFR-06/18; cách đạt mục tiêu phụ thuộc vận hành |
| 7 | Dữ liệu demo giả; log Admin/lỗi 90 ngày có thể truy vết | NFR-07/10, NFR-09 , REQ-AUDIT-01 |
| 8 | Dùng được trên web responsive, trạng thái rõ tiếng Việt | REQ-UI-01; NFR-12/13 là tiêu chí tạm/kiểm chứng được |
| 9 | Mốc demo 50 thao tác đồng thời, p95 xem ≤3 giây / ghi ≤5 giây | NFR-01..03; mục tiêu cho demo, không phải cam kết production |
| 10 | VND, làm tròn đồng | [Giả định] NFR-11; phí chỉ là ước tính từng môn |

### NFR bổ sung từ Chủ dự án

| ID | NFR |
|---|---|
| NFR-A-01 | Mã truy vết kiến trúc cho NFR-14: ứng dụng backend/frontend dùng C#. |
| NFR-A-02 | Mã truy vết kiến trúc cho NFR-15: phần mềm chạy trong Docker Container. |
| NFR-A-03 | Mã truy vết kiến trúc cho NFR-16: password hash Argon2id, salt riêng; không lưu plaintext. |
| NFR-A-04 | Mã truy vết kiến trúc cho NFR-17: bàn giao có bằng chứng ASVS 5.0 Level 2, Top 10:2025, HTTPS và CORS; mức kiểm chứng đã xác nhận tại SRC-16. |
| NFR-A-05 | Mã truy vết kiến trúc cho NFR-20: luồng đăng nhập dùng JWT và refresh token; Architect chốt vòng đời/quản lý và phải giữ RBAC/scope server-side. |

## Bước 2 — Kho quyết định

| Lĩnh vực | Quyết định / ADR | Vì sao cần chốt |
|---|---|---|
| Kiểu kiến trúc và stack | ADR-01 | Một ứng dụng dễ hiểu, tránh phân tán ở quy mô demo |
| Mô hình dữ liệu/nhất quán | ADR-02 | DB là nguồn chuẩn; định danh học kỳ và dữ liệu đầu vào cần rõ |
| Đồng thời/tranh chấp | ADR-03 | Chỗ cuối, xung đột lịch và hai đăng ký cùng SV không thể giải quyết ở UI; cùng SV cũng không được vượt trần 20 tín chỉ |
| Bất đồng bộ | ADR-04 | Chốt không thêm broker/worker nếu không có việc nền yêu cầu |
| Xác thực/phân quyền | ADR-05 | NFR-20 bắt buộc access JWT + refresh token; có vai trò/scope server-side và QR công khai |
| Chính sách hạn mức tín chỉ | ADR-03, ranh giới CreditPolicy | Mảng 1 sở hữu luật trần 20; Mảng 3 sở hữu snapshot ghi danh, tuần tự hóa và thực thi trong transaction |
| Tích hợp L2 | ADR-06 | Baseline chỉ cho dữ liệu chuẩn bị trước, định dạng còn mở |
| Hosting/triển khai | ADR-07 | Cần cách chạy lặp lại mà không chọn nhà cung cấp chưa có ngân sách |
| Backup/khôi phục | ADR-08 | NFR-06/18 mục tiêu RTO/RPO đã chốt và tính toàn vẹn đăng ký |
| Log/giám sát/kiểm toán | ADR-09 | Log Admin/lỗi 90 ngày đã xác nhận; không lưu lịch sử thao tác SV |
| Chuyển dữ liệu cũ | ADR-10 | SRC-13/NFR-10 xác nhận không chuyển dữ liệu thật |
| Chiến lược kiểm thử | ADR-11 | Phải chứng minh luật đăng ký và tranh chỗ cuối |
| Bảo mật/riêng tư/QR | ADR-12 | QR là URL công khai có dữ liệu định danh và lịch học |
| Quy tắc hay đổi/phí | ADR-13 | Phí phụ thuộc năm Khóa và dữ liệu L2, công thức có thể đổi |
| Chi phí/độ phù hợp với nhóm phát triển | ADR-14 | Ưu tiên công nghệ phổ biến, ít vận hành và dễ bảo trì |
| HTTPS/CORS và OWASP acceptance | ADR-15 | Cần tiêu chí bảo mật có thể kiểm chứng |
| Hash mật khẩu Argon2id | ADR-16 | Cần thay hasher mặc định theo yêu cầu |

## Sơ đồ khối

```mermaid
flowchart LR
  S[Sinh viên] --> WEB[Web responsive]
  A[Admin] --> WEB
  V[Người quét QR] --> PUB[Trang xác minh công khai]
  WEB --> APP[CourseReg modular monolith<br/>ASP.NET Core / C#]
  PUB --> APP
  L2[L2: dữ liệu chuẩn bị] --> LOAD[Import command / staging validation]
  LOAD --> APP
  APP --> DB[(PostgreSQL<br/>nguồn dữ liệu chuẩn)]
  APP --> AUTH[JWT access + refresh session]
  APP --> LOG[Log vận hành + audit Admin]
  DB --> BK[Backup mã hóa]
```

## Công nghệ và phiên bản chính

- C# là ngôn ngữ ứng dụng. .NET 10 LTS + ASP.NET Core 10 + EF Core 10; pin SDK/runtime patch và cập nhật bản vá hàng tháng. .NET 10 được hỗ trợ LTS đến 2028-11-14 theo [chính sách Microsoft](https://dotnet.microsoft.com/en-us/platform/support/policy).
- PostgreSQL 17.x; cập nhật minor có kiểm soát trong nhánh 17. [Chính sách hỗ trợ PostgreSQL](https://www.postgresql.org/support/versioning/)
- ASP.NET Core Razor Pages + HTML/CSS responsive (JavaScript tối thiểu) kết hợp Controller-based JSON REST API (`/api/**`), OpenAPI/Swagger UI và `ProblemDetails` (RFC 9457). Cả Razor Pages lẫn API controller đều mỏng và dùng chung cùng use case/application service của các module trong một C# project/deploy; page QR công khai chỉ đọc. Không cần SPA riêng trong baseline.
- Docker Container bắt buộc. Docker Compose cho phát triển/demo với `Dockerfile` multi-stage build, image app riêng và PostgreSQL container có volume persistent cùng healthcheck; `docker compose up` tự chạy EF Core migration và seed dữ liệu mẫu idempotent để hệ thống hoạt động ngay mà không cần thao tác tay. Deploy production dùng image sau reverse proxy HTTPS; không chứa secret trong image.
- Password hasher Argon2id qua abstraction ASP.NET Identity; PHC self-describing string, salt unique, constant-time verify. Tham số chuẩn của dự án là `MemorySize = 65536 KiB` (64 MiB), `Iterations = 3`, `DegreeOfParallelism = 2` (vượt mức tối thiểu OWASP `m=19 MiB, t=2, p=1` và khớp yêu cầu học phần IN4211); [OWASP Password Storage](https://cheatsheetseries.owasp.org/cheatsheets/Password_Storage_Cheat_Sheet.html). Package cụ thể pin sau review dependency/license/security; bọc qua adapter.
- NFR-20 bắt buộc JWT và refresh token. Với Razor Pages/browser, giữ JWT access và opaque refresh trong cookie `HttpOnly`, `Secure`, `SameSite=Strict`; với REST API (`/api/**`), chấp nhận cả `Authorization: Bearer <access JWT>` (phục vụ kiểm thử trực tiếp trên Swagger UI và client tích hợp) lẫn cookie `HttpOnly`. Access token sống 15 phút, refresh token xoay vòng với idle lifetime 7 ngày và absolute lifetime 30 ngày. Lưu hash refresh token và trạng thái session phía máy chủ; chi tiết xác minh/revoke/reuse ở ADR-05. Không nhúng role/scope làm nguồn quyền đáng tin cậy trong token; phân biệt rõ HTTP `401` và `403`.
- OWASP ASVS 5.0 Level 2, rà soát OWASP Top 10:2025, HTTPS và CORS là tiêu chí bàn giao (NFR-17/SRC-16). CORS dùng exact allowlist, không wildcard cùng credentials. [ASVS](https://asvs.owasp.org/) là chuẩn verification; Top 10 là danh mục rủi ro, không phải chứng nhận.
- PDF tạo phía máy chủ từ dữ liệu hiện hành; thư viện QR/PDF phổ biến được chọn trong Developer Specification sau kiểm tra giấy phép và hỗ trợ. QR chứa token ký HMAC gồm `handle`, `version`, `exp` và `key_id`, không chứa MSSV hay dữ liệu học vụ.
- Không dùng Redis, Celery, message broker, microservice, GraphQL hay event sourcing trong baseline.

## Bước 3 — Các ADR

Mỗi quyết định chi tiết nằm trong một file ADR độc lập dưới `docs/adr/`. ADR-01..16 đều ở trạng thái đề xuất; yêu cầu nghiệp vụ được dẫn nguồn theo ID baseline hoặc NFR-A-01..05. Các quyết định đã được tích hợp vào DOC-BA-001 v1.10. Các giả định còn lại không chặn Architect và đều có ID/rủi ro trong baseline.

## Ràng buộc kiến trúc bắt buộc cho Design và Dev

1. Dùng modular monolith C# trong ASP.NET Core: `Identity`, `Catalog` (L2 read-only), `CreditPolicy`, `Registration`, `Periods`, `Fees`, `Documents/QR`, `Audit`. Bên trong mỗi module tổ chức theo các lớp Clean Architecture (`Domain`, `Application`, `Infrastructure`, `Migrations` khi có lưu trữ) và tầng `Presentation` chung ở `CourseReg.Web` (gồm Razor Pages và JSON REST API controllers). Module chỉ gọi nhau qua service/interface công khai trong `CourseReg.Contracts`; không import xuyên vào model nội bộ hay `DbContext` module khác. Không chia microservice riêng.
2. `registration` là chủ sở hữu ghi danh; mọi tạo/hủy, khóa trạng thái liên quan và kiểm tra điều kiện đi qua service nghiệp vụ. Không ghi trực tiếp từ view, serializer, frontend, admin CRUD hay script ngoài import có kiểm soát.
3. PostgreSQL là nguồn chân lý. Thao tác đăng ký/hủy và idempotency key ghi trong một transaction. Dùng constraint DB cho uniqueness và row lock theo thứ tự cố định (student rồi class) trước khi kiểm tra lại điều kiện và ghi.
4. Không tin số chỗ còn hoặc điều kiện đã tính ở client/cache. Trả mã lỗi nghiệp vụ ổn định và thông báo tiếng Việt ở UI; retry cùng khóa idempotency phải trả cùng kết quả.
5. Dữ liệu L2 không sửa qua màn hình Admin. Import chạy validate/staging trước, báo lỗi theo dòng/nhóm, rồi commit nguyên gói theo học kỳ; lỗi không để nửa gói mới hoạt động.
6. Phân quyền mặc định từ chối. Kiểm tra quyền ở server trên mọi page/action/handler và đối tượng; Admin Khoa lọc theo Khoa ở query/service, không chỉ ẩn nút.
7. QR dùng opaque handle + version + `exp` + HMAC theo ADR-12; lookup không nhận MSSV; response allowlist đúng REQ-QR-01, `no-store`, rate limit cơ bản, token không ghi raw vào log. Mọi mutation đổi danh sách tăng version cùng transaction; failed/no-op giữ version. Token hết hạn (`exp`) bị từ chối bằng cùng thông báo chung như token sai/cũ.
8. Ghi log Admin cho cả thành công/thất bại có actor, timestamp, action, target, result; mutation thành công ghi audit cùng transaction, lỗi ghi sau rollback bằng transaction riêng; không ghi payload học vụ/secret thừa và không tạo nhật ký giao dịch thành công của Sinh viên ngoài dữ liệu nghiệp vụ.
9. Không tạo hàng chờ, worker hay luồng bù tự động. Đổi lớp giữ đúng hai thao tác riêng như REQ-CHANGE-01.
10. Không lưu phí như hóa đơn hoặc snapshot thanh toán; tính khoản dự kiến từ dữ liệu/version áp dụng theo kỳ và hiển thị từng môn.
11. Mọi mốc thời gian dùng timezone-aware `Asia/Ho_Chi_Minh`; cửa sổ đăng ký nửa mở [start,end). Giờ lưu DB UTC.
12. Schema thay đổi qua EF Core migration có review; không sửa schema bằng tay. Trong môi trường phát triển/demo (`docker compose up`), entrypoint hoặc startup initializer được phép chạy `Database.MigrateAsync()` và seed dữ liệu mẫu idempotent để stack khởi động hoàn toàn tự động; ở môi trường production tách bước migration có kiểm soát. Secrets qua biến môi trường/secret store, không commit.
13. Razor UI và REST API controllers không nhân bản luật học vụ để quyết định; API lỗi trả `ProblemDetails` (RFC 9457) với HTTP status code chuẩn; server trả kết quả cuối cùng.
14. Argon2id là bắt buộc với tham số `m=65536 KiB` (64 MiB), `t=3`, `p=2`. Mỗi password có salt riêng; hash lưu PHC string gồm thuật toán/tham số/salt/hash; không log password/hash, không dùng hash nhanh. Benchmark login dưới tải và rate limit để tránh memory exhaustion.
15. NFR-17 yêu cầu kiểm tra HTTPS/CORS đạt. Môi trường demo/lab dùng HTTPS; HTTP chuyển sang HTTPS, HSTS và secure cookies bật khi chạy TLS. CORS chỉ exact configured origins, không wildcard; cùng origin thì không mở origin khác.
16. NFR-17 yêu cầu ASVS 5.0 Level 2, rà soát Top 10:2025 và không còn finding Critical/High chưa xử lý. QA lập evidence matrix map control applicable tới code/config/test; ngoại lệ khác phải có owner/lý do/chấp nhận rủi ro.
17. NFR-20 yêu cầu JWT và refresh token cho người đã đăng nhập. Access JWT hết hạn sau 15 phút; refresh token opaque, ngẫu nhiên tối thiểu 256 bit, có idle expiry 7 ngày và absolute expiry 30 ngày, xoay token sau mỗi lần refresh. Chỉ lưu hash token và metadata phiên; phát hiện token đã dùng lại thì thu hồi cả family. Logout thu hồi phiên/family hiện tại; khóa tài khoản hoặc đổi mật khẩu thu hồi mọi phiên. Với Razor Pages/browser, access/refresh cookie dùng `HttpOnly`, `Secure`, `SameSite=Strict` và mọi POST/mutation xác thực bằng cookie (kể cả refresh/logout) đều bắt buộc antiforgery. Với REST API (`/api/**`), chấp nhận thêm `Authorization: Bearer <access JWT>` (không dùng cookie nên không yêu cầu CSRF khi chỉ gửi header Bearer) để phục vụ Swagger UI và client tích hợp; vẫn kiểm tra session chưa bị thu hồi, account active, role/scope hiện hành phía server và phân biệt rõ `401` (chưa xác thực/token hỏng) với `403` (đã xác thực nhưng không đủ quyền). QR công khai không dùng token đăng nhập.

### Ranh giới hạn mức tín chỉ: Mảng 1 và Mảng 3

- Luật nghiệp vụ duy nhất là REQ-CREDIT-01: tối đa 20 tín chỉ ghi danh hiện hành cho mỗi Sinh viên trong từng học kỳ, áp dụng như nhau cho mọi Sinh viên và không dùng học lực.
- **Mảng 1 sở hữu `CreditPolicy`**: hằng/chính sách mức trần 20, hợp đồng policy và phép quyết định thuần `currentActiveCredits + requestedSectionCredits <= 20`; kết quả trả gồm chấp nhận/từ chối, tổng dự kiến và lý do vượt mức. Policy không đọc/ghi enrollment, không quản lý transaction/lock và không triển khai luồng đăng ký.
- **Mảng 3 sở hữu `Registration`**: khóa Sinh viên, đọc các enrollment hiện hành và số tín chỉ của lớp trong cùng học kỳ, tính snapshot tổng hiện hành, gọi hợp đồng `CreditPolicy` bên trong transaction, rồi chịu trách nhiệm ghi enrollment/idempotency/QR version và commit. Mọi thêm/hủy đi qua service này. Mảng 3 không chép số 20 hoặc tự định nghĩa luật hạn mức.
- Mảng 3 cũng sở hữu read model/API cho tổng tín chỉ hiện hành hiển thị ở Tìm lớp và Lớp của tôi; tổng lấy từ enrollment đang hiệu lực, không phải số tín chỉ còn lại hay yêu cầu tốt nghiệp. Mảng 1 không sửa màn hình/luồng đăng ký; Mảng 3 không sửa module/hợp đồng policy. Thay đổi hợp đồng do Architect điều phối, mỗi Mảng chỉ sửa phần thuộc chủ sở hữu đã nêu.
- Student lock phải bao trùm cả đọc tổng, kiểm tra policy và ghi enrollment. Vì vậy nếu hai yêu cầu cùng Sinh viên cùng kỳ đến đồng thời, yêu cầu thứ hai thấy kết quả commit của yêu cầu thứ nhất rồi được đánh giá lại; ví dụ tổng 18 và hai lớp 2 tín chỉ thì chỉ một yêu cầu được chấp nhận.

## Bước 4 — Pre-mortem hai năm

| Nguyên nhân sụp/khó thêm tính năng | Tín hiệu sớm | ADR giảm rủi ro |
|---|---|---|
| Hai giao dịch nhận cùng chỗ cuối hoặc cùng SV vượt 20 tín chỉ | Số active vượt capacity/hạn mức hoặc kiểm thử race thất bại | ADR-02, ADR-03, ADR-11 |
| Điều kiện đăng ký bị rải giữa UI/API | Cùng request cho kết quả khác ở các màn hình | ADR-01, ADR-03 |
| Import L2 nửa gói hoặc sửa nhầm dữ liệu chuẩn | Học kỳ thiếu phạm vi/giá nhưng đã mở | ADR-06 |
| QR cũ còn hiệu lực sau đổi danh sách hoặc retry cấp token khác | QR giấy cũ vẫn trả lớp; cùng thao tác retry đổi token | ADR-03, ADR-12 |
| QR lộ dữ liệu định danh qua token đoán được/log/cache | Request scan không hợp lệ trả dữ liệu; raw token trong log | ADR-12, ADR-09, ADR-15 |
| CORS/TLS cấu hình sai hoặc dependency có lỗ hổng | wildcard origins, HTTP session, dependency Critical/High chưa vá | ADR-15, ADR-14 |
| Argon2id làm login quá tải bộ nhớ hoặc package không được vá | p95 login/memory pressure tăng; không có upgrade path | ADR-16, ADR-11 |
| Refresh token bị đánh cắp/replay hoặc role cũ sống quá lâu | Refresh family reuse không bị thu hồi; quyền cũ còn hiệu lực sau thay đổi | ADR-05, ADR-15 |
| DB hỏng/mất và không khôi phục được | Backup không có restore rehearsal | ADR-08, ADR-14 |
| Công thức phí bị đóng cứng vào UI | Mỗi lần đổi hệ số phải sửa nhiều nơi | ADR-13 |
| Logging biến thành lịch sử giao dịch hoặc chứa PII quá mức | Log phình, payload có MSSV/lịch | ADR-09, ADR-12 |

## Bước 5 — Chạy kịch bản thay đổi

| Kịch bản / nguồn | Thay đổi dự kiến | Thứ vững / thứ phải sửa |
|---|---|---|
| SCN-01 tranh chỗ cuối | Không đổi kiến trúc | ADR-03 khóa lớp + constraint; một thành công |
| SCN-02 phản hồi mất | Không đổi schema nghiệp vụ lớn | ADR-03 idempotency; retry trả kết quả cũ |
| SCN-03/04 khóa lớp, hết đợt | Thay trạng thái | ADR-01/03; lớp khóa không gỡ enrollment, thời điểm kiểm tra tại commit |
| SCN-05/06 phạm vi Admin/môn | Query theo scope | ADR-05/13; thay đổi ở policy service, không UI-only |
| SCN-07/08 tiên quyết/lịch | Luật nghiệp vụ | ADR-13; thêm/đổi rule và tests; không đụng hạ tầng |
| SCN-09 chốt lịch sử | Đóng kỳ | ADR-02; snapshot cuối kỳ trong transaction; dữ liệu cũ giữ nguyên |
| SCN-10 phí theo năm Khóa | Đổi biểu giá/hệ số | ADR-13; thay strategy/config version, cần BA xác nhận semantics và kiểm tra lại hiển thị |
| SCN-11 thiếu L2 | Chặn mở đợt | ADR-06; report validation, không bật dữ liệu dở dang |
| SCN-12 tài khoản khóa | Từ chối action, giữ enrollment | ADR-05; central account policy |
| SCN-18 vượt hạn mức 20 tín chỉ | Mảng 3 tuần tự hóa yêu cầu theo Sinh viên rồi gọi policy Mảng 1 trên tổng hiện hành | ADR-03; policy thuần và snapshot trong cùng transaction; hủy làm giảm tổng |
| SCN-13/14/16/17 QR cũ, giả, mobile, no-op | Mỗi mutation đổi danh sách làm version tăng và QR mới; QR cũ hiện thông báo chung; failed/no-op giữ QR hiện hành | ADR-03/12; transaction version + HMAC, public allowlist |
| [Giả định] FUT-01 cập nhật L2 định kỳ | Thêm import phiên bản hoặc adapter nguồn | ADR-06 giữ adapter; cần BA chốt sửa dữ liệu nào được phép khi đợt chạy |
| [Giả định] FUT-02 đổi phí | Cấu hình công thức/biểu phí theo hiệu lực | ADR-13; cần lịch sử phiên bản để kết quả trước đó không đổi ngoài ý muốn |
| [Giả định] FUT-03 payment/waitlist/quota | Tính năng mới | Thêm module/luật và CR BA; không nằm trong baseline, không có queue sẵn |
| [Giả định] FUT-04 QR hết hạn theo thời gian hoặc hạn chế thêm người xem | Bổ sung thời hạn hoặc bước xác minh người dùng | ADR-12; semantics cần CR nếu chính sách riêng tư thay đổi |
| [Giả định] FUT-05 nhiều nguồn identity | Thay auth adapter | ADR-05; cần mapping role/scope mới, không tin claim client |

## Tác động nghiệp vụ gửi BA

**Nguồn:** DOC-BA-001 v1.10. Các mục dưới đây tóm tắt tác động tới người sử dụng theo baseline đã xác nhận.

1. **ADR-03 — Hai đăng ký gần đồng thời của cùng Sinh viên:** hệ thống tuần tự hóa theo Sinh viên. Yêu cầu sau đọc lại danh sách đã commit, kiểm tra lại lịch/môn và hạn mức tín chỉ. Nếu tổng hiện hành là 18 và hai lớp yêu cầu mỗi lớp 2 tín chỉ, tối đa một yêu cầu thành công; tổng không vượt 20.
2. **REQ-CREDIT-01, ADR-03 — Hạn mức chung:** đúng 20 tín chỉ được phép; yêu cầu làm tổng vượt 20 bị từ chối. Hủy lớp giảm tổng hiện hành. Mức trần giống nhau cho mọi Sinh viên, không xét học lực. Tìm lớp và Lớp của tôi chỉ hiển thị tổng hiện hành, không hiển thị số còn lại hay tín chỉ tốt nghiệp.
3. **ADR-03 — Mất phản hồi rồi gửi lại:** retry cùng request key trả kết quả đã lưu, không tạo lượt ghi danh mới; giao diện giữ key cho retry của cùng thao tác.
4. **NFR-20, ADR-05 — Đăng nhập:** access JWT hết hạn sau 15 phút; refresh token có thể gia hạn phiên đến 7 ngày không hoạt động, tối đa 30 ngày tuyệt đối, nếu tài khoản và phiên còn hợp lệ. Khi logout/khóa tài khoản/đổi mật khẩu, phiên liên quan bị thu hồi theo ADR-05; người dùng cần đăng nhập lại khi refresh không còn hiệu lực. Mỗi thao tác vẫn được kiểm tra quyền hiện hành phía máy chủ.
5. **ADR-06 — Bộ dữ liệu L2 có lỗi:** Admin/ops nhận báo cáo dòng/nhóm dữ liệu không hợp lệ; không thể mở đợt bằng một phần bộ dữ liệu mới. Định dạng gói L2 còn là [Giả định] ASM-08 và được chốt trong Developer Specification.
6. **ADR-06 — L2 đổi sức chứa/lịch khi kỳ đang chạy:** bộ dữ liệu của học kỳ đang chạy bị đóng băng; cập nhật không tự áp dụng vào lớp đang dùng mà chỉ có hiệu lực khi nạp cho lần/kỳ sau. Trường hợp cần cập nhật dữ liệu ngay giữa kỳ nằm ngoài baseline.
7. **ADR-08 — Host demo hỏng:** mục tiêu chấp nhận là RTO 30 phút và RPO 24 giờ (NFR-06/NFR-18). Đề xuất backup mã hóa mỗi 12 giờ, copy sang máy khác trong lab và diễn tập phục hồi full stack; NFR-05 bao phủ lỗi ứng dụng/giao dịch khi kho dữ liệu còn hoạt động. Nhóm dự án vận hành/giữ backup; vị trí lưu thuộc runbook.
8. **ADR-09 — Log Admin:** có thể tra ai đổi trạng thái lớp/đợt/tài khoản và kết quả trong 90 ngày; log không lưu chuỗi đăng ký/hủy thành công của Sinh viên. Lịch sử cuối kỳ vẫn tồn tại theo REQ-HIST-01.
9. **ADR-12 — Người có QR:** QR hiện hành là chìa khóa xem danh sách đăng ký; người nhận có thể chuyển tiếp URL/ảnh QR trong khi danh sách chưa đổi và chưa quá hạn `exp`. QR có thời hạn hiệu lực mặc định 30 ngày kể từ ngày xuất (không vượt thời điểm đóng học kỳ); ngoài ra mỗi mutation đổi danh sách vẫn làm token cũ hết hiệu lực ngay lập tức. QR không chứng minh người cầm là Sinh viên.
10. **ADR-03/12 — Đổi đăng ký sau khi in phiếu:** mỗi thay đổi danh sách ghi danh thành công làm QR cũ mất hiệu lực và tạo QR mới. Bản giấy cũ vẫn còn nhưng người quét chỉ thấy thông báo chung, không thấy dữ liệu; Sinh viên phải xuất phiếu mới. Thao tác fail hoặc retry không đổi danh sách giữ QR hiện hành (cùng `exp` nếu vẫn còn hạn).
11. **ADR-13 — Giá/hệ số phí đổi trong tương lai:** khoản dự kiến được tính từ dữ liệu giá theo niên khóa và công thức hiện tại; kiến trúc không coi khoản phí là hóa đơn hoặc lưu bản chốt thanh toán. Muốn giữ lịch sử giá/cách tính theo phiên bản phải bổ sung quy tắc hiệu lực.
12. **ADR-10 — Lịch sử trước khi CourseReg chạy:** demo dùng dữ liệu giả, không nhập dữ liệu thật từ hệ thống cũ. Có thể nạp lịch sử giả để minh họa; lịch sử thật trước ngày go-live nằm ngoài baseline hiện tại.

**Các giả định còn lại:** NFR-01..08, NFR-10, NFR-14..20 và SRC-07..21 là baseline đã xác nhận, gồm JWT/refresh, hạn mức chung, tải demo, RPO/RTO, log, dữ liệu giả, C#, Docker, Argon2id, security acceptance, mạng lab và backup. NFR-09 và NFR-13 là tiêu chí vận hành đã thống nhất; NFR-11/12 và ASM-04/05/08/09/11/12/17/18/20/21 vẫn mang nhãn [Giả định] về ánh xạ năm Khóa, tiền/làm tròn, định dạng L2/PDF, timezone, khoảng nghỉ lớp, accessibility, ngân sách và phạm vi riêng tư khi còn demo; không chặn kiến trúc hiện tại.

**Quyết định kiến trúc:** Modular monolith với 4 lớp Clean Architecture bên trong từng module; C#/.NET 10 LTS + ASP.NET Core Razor Pages kết hợp Controller-based JSON REST API + Swagger UI + `ProblemDetails` (RFC 9457), PostgreSQL 17; Rich Domain Model với factory method và tối thiểu 3 Design Pattern thực tế; import L2 staged/atomic; transaction + row locks + idempotency cho đăng ký/hủy; `CreditPolicy` tách khỏi `Registration`; JWT access + refresh token (hỗ trợ cả cookie `HttpOnly` và `Authorization: Bearer` cho REST API); RBAC/scope server-side; Argon2id (`65536 KiB / 3 / 2`); QR opaque handle + version + `exp` + HMAC; xUnit + Moq + WebApplicationFactory + Coverlet (≥50%); Docker multi-stage + Compose zero-touch; HTTPS + restrictive CORS + OWASP ASVS 5.0 L2 evidence; không worker/broker/microservice. Chi tiết tại `docs/adr/ADR-01` đến `ADR-16`.

**Rà soát tác động nghiệp vụ:** Các hệ quả dưới đây được đối chiếu với DOC-BA-001 v1.10. Các thay đổi trong baseline v1.10 đã được tích hợp; không còn câu hỏi cần Chủ dự án quyết định cho các lựa chọn kiến trúc này. Chi tiết giao cho Design gồm cấu trúc trang/endpoint refresh, schema/session, ánh xạ interface `CreditPolicy` vào application contract và wireframe hiển thị tổng tín chỉ; giữ nguyên semantics/ownership đã chốt ở trên.

## Bước 6 — Tự phản biện

1. **Một web process/monolith có thể là điểm nghẽn.** Chấp nhận cho demo 50 người ; PostgreSQL và module boundaries cho phép scale ngang web process nếu spike cho thấy cần.
2. **Khóa student khi đăng ký có thể tuần tự hóa quá nhiều request của cùng SV.** Đây là tradeoff cần thiết để chống hai đăng ký lịch xung đột; chỉ khóa cùng người, không toàn hệ thống. Đo bằng spike ADR-03.
3. **QR bearer token có thể bị chuyển tiếp.** Baseline chủ ý cho người cầm QR xem dữ liệu, không chứng minh danh tính người cầm (REQ-QR-01); QR sống khi dữ liệu còn và danh sách chưa đổi. Opaque handle + HMAC + version revoke token cũ, nhưng không ngăn người nhận chuyển tiếp QR hiện hành. Không log/cache token; nếu cần ràng buộc người xem, yêu cầu nghiệp vụ khác.
4. **Nạp L2 theo gói có thể khó khi nguồn bẩn.** Chấp nhận validation report và staging; nếu lỗi dữ liệu thường xuyên, đưa quy trình sửa nguồn/đối soát thành yêu cầu BA, không cho Admin sửa dữ liệu chuẩn tùy tiện.
5. **Mốc tải/phục hồi đã xác nhận chỉ dành cho demo.** Không gọi là SLA production; Architect/QA kiểm chứng NFR-01..03, còn runbook vận hành ghi cách backup/restore để đáp ứng NFR-06/18.

## Bước 7 — Spike đề xuất

**SPIKE-01 : cạnh tranh chỗ cuối + retry + xung đột lịch cùng Sinh viên.** Tạo ASP.NET Core endpoint tối giản chạy cùng PostgreSQL, lớp có đúng 1 chỗ, bắn 50 yêu cầu song song (50 SV khác nhau), sau đó 10 retry cùng request key và 2 request đồng thời của cùng SV vào hai lớp trùng lịch.

**Đạt nếu:** (a) chính xác một ghi danh thành công cho chỗ cuối, active count không vượt capacity; (b) retry không tạo bản ghi thứ hai và trả kết quả nhất quán; (c) cùng SV không thể giữ hai lớp trùng lịch; (d) không deadlock trong 100 vòng lặp; (e) p95 ghi ≤5 giây ở workload NFR-02/03 . Báo cáo p95 riêng và phiên bản DB/runtime. Mốc này áp dụng cho demo, không biến thành cam kết production.

**SPIKE-02 : khôi phục mất toàn bộ máy chủ.** Dùng gói bàn giao thực tế: container image hoặc artifact offline, Compose/config đã version-control, secret/config recovery theo runbook và backup PostgreSQL mã hóa được nhóm dự án giữ ngoài máy chủ. Bắt đầu từ máy lab sạch; tính thời gian tới khi người dùng đăng nhập và dữ liệu mới nhất được phục hồi.

**Đạt nếu:** toàn bộ dịch vụ chạy lại trong ≤30 phút và dữ liệu mất không quá 24 giờ so với lúc sự cố, lặp ít nhất hai lần; log kết quả, restore point, image/tag, bước lỗi và người thực hiện. Mốc NFR-06/18; dữ liệu test vẫn là dữ liệu giả. Nếu fail, sửa runbook/backup/deployment trước bàn giao.

## Câu hỏi nghiệp vụ còn mở và giả định tạm

Không còn câu hỏi nghiệp vụ cần Chủ dự án trả lời trước khi Architect tiếp tục. Các giả định không chặn còn lại gồm định dạng gói L2 (ASM-08), ánh xạ năm nhập học và làm tròn phí (ASM-04/05), biên thời gian/lịch (ASM-09/11), định dạng phiếu (ASM-12), tiêu chuẩn giao diện/accessibility (ASM-17/18), ngân sách/ngày production (ASM-20), và quy định ngoài phạm vi demo giả (ASM-21). Chi tiết runbook backup do nhóm vận hành chốt để đáp ứng RPO/RTO đã xác nhận.

## Trạng thái bàn giao

Kiến trúc/ADR là đề xuất dựa trên DOC-BA-001 v1.10; các quyết định đã được tích hợp. Các giả định còn lại không chặn Architect. Design chốt cấu trúc trang/endpoint, schema token/session, ánh xạ application contract và wireframe tổng tín chỉ theo ranh giới kiến trúc ở trên. Design không đổi lifetime/quy tắc token hoặc chuyển việc khóa/snapshot/transaction đăng ký sang `CreditPolicy`; Mảng 1 và Mảng 3 tiếp tục sửa phần thuộc chủ sở hữu tương ứng. Chỉ tuyên bố security acceptance sau khi QA có evidence theo ADR-15/16.
