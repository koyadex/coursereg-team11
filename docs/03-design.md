# CourseReg — Thiết kế sản phẩm và phần mềm

**Mã tài liệu:** DOC-DESIGN-001

**Nguồn nghiệp vụ:** DOC-BA-001 v1.10, docs/01-requirements.md.

**Nguồn kiến trúc:** docs/02-architecture.md và ADR-01 đến ADR-16.

**Trạng thái:** Thiết kế chi tiết để Dev/QA triển khai; các giả định còn mở được nêu tại mục 3.

**Quy ước:** yêu cầu đã xác nhận là baseline; nội dung thiết kế và kiểm chứng là phương án của nhóm; [Giả định] là chi tiết chưa được xác nhận. Các mã MOD-, TEST- và TASK- là định danh truy vết trong tài liệu này.

## 1. Đầu vào đã đọc và ràng buộc thiết kế

### 1.1 Đầu vào

- Căn cứ DOC-BA-001 v1.10 trong docs/01-requirements.md: vai trò, REQ-DATA đến REQ-UI, NFR-01..20, SCN-01..18, FUT-01..05, giả định và câu hỏi còn mở.
- Nguồn kiến trúc gồm docs/02-architecture.md và ADR-01..ADR-16 theo baseline v1.10; tác động nghiệp vụ được trình bày trong tài liệu kiến trúc.
- Các ADR-01..ADR-16 bao gồm: kiến trúc stack; PostgreSQL; đồng thời/idempotency; xử lý đồng bộ; auth/quyền; import L2; hosting; backup/restore; audit/log; không migrate dữ liệu thật; chiến lược test; bảo mật QR; quy tắc phí; chi phí và khả năng bảo trì; HTTPS/CORS/OWASP; Argon2id.
- Không có mâu thuẫn giữa yêu cầu và ADR cần xử lý thêm. Các chi tiết còn mở được tiếp tục với giả định tạm tại mục 3; không có phần thiết kế bị chặn.

### 1.2 ADR và ràng buộc ảnh hưởng thiết kế nhiều nhất

| ADR | Nguồn | Ràng buộc ảnh hưởng tới thiết kế |
|---|---|---|
| ADR-01 | | C#/.NET 10, ASP.NET Core Razor Pages + lớp Controller-based JSON REST API (`/api/**`) + OpenAPI/Swagger UI + `ProblemDetails` (RFC 9457), HTML/CSS responsive, JavaScript tối thiểu; modular monolith với 4 lớp Clean Architecture bên trong từng module, một lần triển khai. Không chọn SPA riêng. |
| ADR-02 | | PostgreSQL 17 là nguồn dữ liệu chuẩn; ràng buộc quan hệ, transaction và dữ liệu snapshot lịch sử là một phần của thiết kế. |
| ADR-03 | | Đăng ký/hủy tuần tự hóa theo Sinh viên và lớp theo thứ tự khóa cố định; kiểm tra lại điều kiện trong transaction; idempotency key và kết quả lưu cùng transaction. Không tính chỗ ở client. |
| ADR-04 | | Xử lý đồng bộ; không worker, broker hay danh sách chờ trong baseline. Lớp đầy bị từ chối ngay. |
| ADR-05 | | Access JWT 15 phút; refresh opaque tối thiểu 256 bit, idle 7 ngày/absolute 30 ngày, xoay vòng mỗi lần refresh và replay thu hồi cả family. Razor Pages giữ cookie `HttpOnly`, `Secure`, `SameSite=Strict` + CSRF; REST API (`/api/**`) chấp nhận song song `Authorization: Bearer` header (phục vụ Swagger UI/client) và cookie `HttpOnly`; session/account/role/scope hiện hành được kiểm ở server, phân biệt rõ `401` và `403`. Trang QR công khai không dùng đăng nhập. |
| ADR-06 | | Gói L2 được staging/validate rồi activate nguyên gói; dữ liệu chuẩn chỉ đọc và dữ liệu kỳ đang chạy bị đóng băng. |
| ADR-07 | | Docker multi-stage build + Compose cho lab/demo, web + PostgreSQL có healthcheck và persistent volume, secret ngoài image, tự chạy EF migration + seed dữ liệu mẫu idempotent khi `docker compose up` trong dev/demo, HTTPS ở môi trường nghiệm thu. |
| ADR-08 | | Backup mã hóa ngoài host mỗi 12 giờ, cảnh báo tuổi backup và diễn tập full restore; mục tiêu RPO 24 giờ/RTO 30 phút. |
| ADR-09 | | Audit Admin append-only 90 ngày; lỗi vận hành có structured log đã lọc dữ liệu nhạy cảm; không ghi lịch sử từng lần đăng ký/hủy của Sinh viên. |
| ADR-10 | | Demo chỉ dùng dữ liệu giả; không migrate dữ liệu Sinh viên thật. |
| ADR-11 | | Unit test (`xUnit + Moq`), API integration test (`WebApplicationFactory`), integration/race test PostgreSQL thật, browser acceptance, độ bao phủ **Coverlet ≥ 50%**, CI xuất báo cáo coverage + badge trong `README.md`, bảo mật và restore rehearsal; test auth lifecycle (`401`/`403`, cookie/Bearer) và toàn bộ AC-CREDIT-01..05 là bắt buộc. |
| ADR-12 | | QR là token opaque `handle.version.exp.key_id.mac` ký HMAC; `version` tăng cùng mutation đổi danh sách đã commit và `exp` (mặc định 30 ngày, cắt tại thời điểm đóng học kỳ) nằm trong payload được ký. QR cũ/hết hạn/giả trả thông báo chung; response allowlist, no-store, rate limit, không log token. |
| ADR-13 | | Luật phạm vi, tiên quyết, lịch và cùng môn nằm trong `IRegistrationRule` strategies/`RegistrationPolicy`; phí trong `FeeCalculator`/`IFeeFormulaStrategy`; không rải luật ở UI/API, không thêm rule engine. |
| ADR-14 | | Chọn thành phần phổ biến, dễ bảo trì; không thêm dịch vụ vận hành/chi phí thường trực nếu baseline không yêu cầu. |
| ADR-15 | | ASVS 5.0 Level 2, rà Top 10:2025, không finding Critical/High chưa xử lý; HTTPS, HSTS/secure cookies và CORS exact allowlist; CSRF bắt buộc cho mọi mutation xác thực bằng cookie (request thuần `Authorization: Bearer` không dùng cookie nên không yêu cầu CSRF). |
| ADR-16 | | Argon2id qua ASP.NET Identity adapter dùng thư viện đã review; tham số chuẩn **`MemorySize = 65536 KiB`, `Iterations = 3`, `DegreeOfParallelism = 2`**; salt riêng, PHC hash, verify constant-time, rate limit login; không tự viết thuật toán. |

## 2. Vai trò → mục tiêu → màn hình/luồng

### 2.1 Bản đồ vai trò

| Vai trò và nguồn | Mục tiêu | Màn hình/luồng |
|---|---|---|
| Sinh viên , ROLE-01 | Chọn lớp phù hợp, đăng ký/hủy đúng điều kiện, biết trạng thái và lịch hiện hành, xem lịch sử cuối kỳ, khoản dự kiến từng môn, xuất lịch/phiếu QR. | S-01 Đăng nhập; S-02 Tổng quan; S-03 Danh sách lớp và lọc; S-04 Chi tiết/lịch lớp; S-05 Lớp đang đăng ký; S-06 Lịch cá nhân/PDF; S-07 Lịch sử; S-08 Phiếu QR. |
| Admin Khoa , ROLE-02/04/06 | Quản đợt và nhóm trong Khoa được giao; xem số chỗ tổng hợp; khóa/mở lớp thuộc trọn phạm vi Khoa; tra và khóa/mở tài khoản Sinh viên trong Khoa. | A-01 Tổng quan Admin; A-02 Đợt; A-03 Lớp và sức chứa; A-04 Tra/khóa tài khoản. Không có thao tác đóng học kỳ toàn trường. |
| Admin cấp cao , ROLE-03/04/06 | Làm mọi thao tác Admin Khoa trên toàn trường và đóng vòng đăng ký học kỳ. | A-01..A-04; A-05 Đóng học kỳ. |
| Bên xác minh QR , ROLE-07 | Quét phiếu, đọc danh sách và lịch hiện hành được QR cho phép. Không đăng nhập, không tìm theo MSSV, không xem học phí. | V-01 Trang xác minh QR công khai, responsive, chỉ đọc. |

### 2.2 Luồng chính

1. **Sinh viên xem và đăng ký :** S-01 → S-02 → S-03 lọc học kỳ/lớp → S-04 xem lịch và khoản dự kiến → xác nhận đăng ký → S-05 kết quả/lớp hiện hành. Server kiểm lại mọi luật tại thời điểm ghi. Trạng thái chỗ hiển thị là thông tin tham khảo; kết quả đăng ký mới là quyết định cuối.
2. **Sinh viên hủy/đổi lớp :** S-05 → xác nhận hủy → kết quả. Nếu đổi lớp, sau khi hủy thành công người dùng tự gửi yêu cầu đăng ký lớp mới như thao tác riêng; nếu bước đăng ký mới thất bại, lớp cũ vẫn đã hủy và UI nói rõ. Không có hoàn tác tự động.
3. **Sinh viên xem lịch/lịch sử :** S-05/S-06 cho học kỳ đang chạy; S-07 cho học kỳ đã đóng, chỉ hiển thị snapshot cuối kỳ. Xuất PDF lịch chỉ lấy lớp còn hiệu lực tại thời điểm yêu cầu.
4. **Sinh viên xuất phiếu :** S-08 chỉ khả dụng khi còn ít nhất một lớp hiện hành. PDF có thông tin đã chốt trong REQ-QR-01; QR trỏ tới trang xác minh và không nhúng PII vào token. Thay đổi danh sách sau đó làm QR trên bản phiếu cũ hết hiệu lực.
5. **Admin quản lý :** A-01 → chức năng theo quyền → xem lại phạm vi/hậu quả → xác nhận mutation → kết quả. Admin Khoa chỉ nhận dữ liệu trong Khoa; server áp scope ngay cả khi URL/ID bị sửa.
6. **Đóng học kỳ :** Admin cấp cao chọn học kỳ → xem số ghi danh sẽ chốt → xác nhận → hệ thống chụp danh sách còn hiệu lực và đóng kỳ trong một transaction. Nếu transaction lỗi thì kỳ còn mở và không có snapshot một phần.
7. **Xác minh QR :** camera/QR reader mở URL công khai → V-01 xác thực MAC/version → nếu hợp lệ hiển thị chỉ họ tên, MSSV, học kỳ, danh sách lớp/học phần, lịch học và thời điểm tra cứu; nếu sai/cũ/không được nhận diện trả cùng một thông báo chung, không lộ dữ liệu.

### 2.3 Điều hướng và khung trang

- Trang Sinh viên có thanh điều hướng: **Tổng quan**, **Tìm lớp**, **Lớp của tôi**, **Lịch**, **Lịch sử**. **Phiếu QR** nằm ở Lớp của tôi/Lịch và là hành động có ngữ cảnh học kỳ, không phải chức năng tra cứu.
- Trang Admin có thanh điều hướng: **Tổng quan**, **Đợt đăng ký**, **Lớp học phần**, **Tài khoản Sinh viên**; chỉ Admin cấp cao thấy thêm **Đóng học kỳ**. Không có mục quản lý dữ liệu môn/lịch/giá L2 hay sửa ghi danh.
- Trang xác minh QR là layout độc lập, không có header đăng nhập, menu nội bộ, form MSSV hay liên kết liệt kê Sinh viên.
- Mỗi trang có tiêu đề rõ, breadcrumb khi có nhiều cấp, vùng thông báo trạng thái, nội dung chính và footer nhỏ nêu “CourseReg — dữ liệu đăng ký hiện hành”. Tên Sinh viên/ID không xuất hiện trên lỗi QR không hợp lệ.

## 3. UI/UX, wireframe và trạng thái

### 3.1 Wireframe mô tả

Các mô tả sau là wireframe ở mức cấu trúc, đủ để Dev dựng Razor Pages mà không chọn thêm công nghệ frontend. **S-03 Tìm lớp — desktop**

    [CourseReg | Tổng quan | Tìm lớp | Lớp của tôi | Lịch | Lịch sử]
    Tìm lớp học phần                     Học kỳ: HK1 2025–2026 [đang mở]
    Tổng tín chỉ đang đăng ký: 18
    [Tìm mã/tên môn________________] [Khoa/Ngành v] [Chỉ còn chỗ □] [Lọc]
    Kết quả: 12 lớp
    ┌ Môn / Lớp ────────┬ Tín chỉ ┬ Lịch ──────────┬ Chỗ tham khảo ┬ Phí dự kiến ┬ Xem ┐
    │ CSC101 / 01       │ 3       │ T2 08:00–10:00 │ Còn 4         │ 1.650.000đ │ [...]│
    └───────────────────┴─────────┴────────────────┴───────────────┴────────────┴──────┘

**S-03 Tìm lớp — điện thoại**

    [☰] Tìm lớp                         [HK1 2025–2026 v]
    [Tìm mã/tên môn__________________]
    [Bộ lọc] [Còn chỗ]
    Tổng tín chỉ đang đăng ký: 18
    12 lớp phù hợp
    CSC101 — Cơ sở dữ liệu
    Lớp 01 · 3 tín chỉ · T2, 08:00–10:00
    Còn 4 chỗ (có thể thay đổi) · Dự kiến 1.650.000đ
    [Xem lịch và điều kiện] [Đăng ký]

**S-05 Lớp của tôi**

    Lớp của tôi · HK1 2025–2026
    Tổng tín chỉ đang đăng ký: 18
    CSC101 — Lớp 01 · 3 tín chỉ · T2, 08:00–10:00
    [Hủy lớp] [Xuất lịch PDF] [Xuất phiếu QR]

**A-02 Đợt đăng ký**

    Đợt đăng ký
    [Học kỳ v] [Trạng thái v] [Tạo đợt]
    HK1 2025–2026 · Đang mở · 3 nhóm · 10/08 08:00 — 15/08 17:00
    Nhóm: CNTT–K25, CNTT–K26, Toán–K25
    [Đóng sớm]    (các trường L2 chỉ đọc, không có nút sửa)
    Tạo đợt: học kỳ / nhóm Ngành+Khóa chọn rõ / bắt đầu / kết thúc / kiểm tra dữ liệu

**V-01 Xác minh QR**

    CourseReg — Xác minh phiếu đăng ký
    Trạng thái: ĐANG HIỆU LỰC
    Sinh viên: Nguyễn An · Mã SV: SV-DEMO-001
    Học kỳ: HK1, niên khóa 2025–2026
    Lớp đăng ký hiện hành:
      CSC101 — Cơ sở dữ liệu · Lớp 01
      Thứ 2, 08:00–10:00 · Phòng A-201
    Tra cứu lúc: 12/12/2026 14:05 (giờ Việt Nam)

### 3.2 Đặc tả màn hình

| Màn hình | Thành phần/nhãn và hành động | Quyền và dữ liệu |
|---|---|---|
| S-01 Đăng nhập | Tiêu đề “Đăng nhập CourseReg”; nhãn “Mã sinh viên hoặc tài khoản Admin”, “Mật khẩu”; nút “Đăng nhập”; liên kết trợ giúp do đơn vị vận hành cung cấp nếu có. | Chỉ phát access JWT và refresh token sau khi xác thực hợp lệ. Thông báo lỗi không tiết lộ tài khoản có tồn tại hay không. |
| S-02 Tổng quan SV | “Học kỳ đang mở”; trạng thái đợt của nhóm; số lớp hiện hành; lời nhắc về giờ đóng; CTA “Tìm lớp”, “Xem lịch”, “Xuất phiếu”. | Không hiển thị học vụ/đăng ký của Sinh viên khác. Nếu chưa có học kỳ/đợt phù hợp thì giải thích trạng thái và link lịch sử. |
| S-03 Danh sách lớp | Tìm theo mã/tên môn; lọc học kỳ, ngành/phạm vi được phép, còn chỗ; sắp xếp theo mã môn/lớp. Hiển thị “Tổng tín chỉ đang đăng ký: {currentActiveCredits}” cho học kỳ được chọn, cùng môn/lớp, tín chỉ, lịch, chỗ tham khảo, phí dự kiến từng môn và “Chi tiết”. | Tổng tín chỉ lấy từ các lớp ghi danh hiện hành của chính Sinh viên trong học kỳ; không hiển thị số tín chỉ còn lại hoặc tổng tín chỉ tốt nghiệp. Các lớp trùng lịch vẫn hiện; không có tổng học phí. |
| S-04 Chi tiết lớp | Tên/mã môn, mã lớp, tín chỉ, giảng viên/phòng/lịch từng buổi, số chỗ tham khảo, khoản dự kiến; nút “Đăng ký lớp”. Lịch trùng với lớp hiện tại được đánh dấu “Trùng lịch với lớp …” khi biết từ hồ sơ của chính người dùng. | Xem chi tiết không giữ chỗ. Nút đăng ký bị disable khi người dùng chưa xác thực hoặc đợt không thể thao tác, nhưng server vẫn xác nhận cuối cùng. |
| S-05 Lớp của tôi | Nhóm theo học kỳ; trên nhóm học kỳ được chọn hiển thị “Tổng tín chỉ đang đăng ký: {currentActiveCredits}”; thẻ mỗi lớp, trạng thái và lịch; nút “Hủy lớp”, “Xuất lịch PDF”, “Xuất phiếu QR”. | Tổng được tính từ ghi danh hiện hành, cập nhật sau đăng ký/hủy; không hiển thị tín chỉ còn lại. Hủy chỉ khả dụng khi có đợt phù hợp mở và kỳ chưa đóng. Có chỗ hiện hành thì cho xuất phiếu; không còn lớp thì giải thích vì sao không thể xuất. |
| S-06 Lịch cá nhân | Lưới thứ 2–CN, giờ theo ngày, tên lớp/phòng; chế độ danh sách trên điện thoại; nút “Tải PDF lịch”. | Chỉ lớp hiện hành của kỳ được chọn; PDF không chứa học phí. Nếu không có lớp: “Bạn chưa có lớp đăng ký trong học kỳ này.” |
| S-07 Lịch sử | Bộ chọn niên khóa/học kỳ; chỉ các kỳ có snapshot không rỗng; mỗi kỳ có lớp cuối cùng còn hiệu lực khi đóng kỳ. | Chỉ dữ liệu của chính Sinh viên; kỳ đóng chỉ đọc. Kỳ trống không xuất hiện. |
| S-08 Phiếu QR | Tóm tắt trước khi tải: tên, MSSV, học kỳ, lớp/lịch, số tín chỉ từng lớp, tổng tín chỉ, thời điểm xuất, thời điểm hết hạn; nút “Tải phiếu PDF”. Hiển thị cảnh báo “Mỗi lần thay đổi danh sách lớp hoặc khi quá hạn hiệu lực, phiếu cũ hết hiệu lực.” | Chỉ khi có ≥1 lớp hiện hành. Tải PDF phía server; QR hiện hành kèm `exp`, token không hiển thị dạng văn bản. Không có giá/học phí. |
| A-01 Tổng quan Admin | Thẻ học kỳ, đợt sắp mở/đang mở/đã đóng; cảnh báo thiếu dữ liệu chuẩn; link chức năng. | Chỉ tổng hợp trong scope Admin. Dữ liệu đầu vào thiếu được nêu theo nhóm lỗi, không cho mở đợt. |
| A-02 Đợt | Danh sách/chi tiết đợt, tạo đợt, chọn rõ nhóm Ngành+Khóa, giờ bắt đầu/kết thúc, đóng sớm. Hiển thị trạng thái L2 “Đủ dữ liệu/Chưa đủ dữ liệu”. | Admin Khoa chỉ chọn nhóm thuộc Khoa; không có mặc định toàn trường. Confirm trước đóng sớm. |
| A-03 Lớp và sức chứa | Tìm/lọc lớp trong scope; mã/tên môn, sức chứa, đang đăng ký, còn chỗ, trạng thái nhận đăng ký; nút “Khóa nhận đăng ký” / “Mở nhận đăng ký”. | Không có roster, danh sách MSSV hay sửa enrollment/giờ/giá/sức chứa. Môn dùng chung ngoài scope chỉ Admin cấp cao được đổi trạng thái. |
| A-04 Tài khoản SV | Tìm theo MSSV; kết quả chỉ gồm MSSV, tên, trạng thái khóa; nút khóa/mở. | Không hiển thị lịch sử/điểm/hồ sơ/ghi danh. Confirm khóa nói rõ ghi danh vẫn giữ chỗ và SV không thể tự hủy khi bị khóa. |
| A-05 Đóng học kỳ | Chọn học kỳ, số lượng lớp sẽ vào snapshot, cảnh báo chỉ đọc sau đóng; nút “Đóng học kỳ”. | Admin cấp cao. Confirm bắt buộc; đóng thành công không có thao tác sửa lịch sử hay mở kỳ trong baseline. |
| V-01 QR công khai | Kết quả chỉ gồm họ tên, MSSV, học kỳ, danh sách lớp/học phần, lịch học và thời điểm tra cứu; thông báo chung cho mọi token sai/cũ/không nhận diện. | Không yêu cầu đăng nhập, không tìm kiếm MSSV, không tín chỉ/học phí, không token/log/cache. |

### 3.3 Nhãn, trạng thái và xác nhận

- Trạng thái tải: vùng nội dung giữ bố cục bằng skeleton; nút gửi hiện “Đang xử lý…” và vô hiệu hóa double click. Timeout không được tự thông báo thành công.
- Trạng thái rỗng: nêu nguyên nhân và hành động hợp lệ, ví dụ “Chưa có lớp phù hợp với bộ lọc” + “Xóa bộ lọc”; không dùng trang trống.
- Thành công: thông báo tiếng Việt có đối tượng, như “Đăng ký thành công lớp CSC101-01.” Sau mutation danh sách, bổ sung “Phiếu QR trước đó đã hết hiệu lực; hãy tải phiếu mới.”
- Từ chối nghiệp vụ: hiển thị nguyên nhân có thể hành động: “Lớp đã đủ chỗ”, “Lịch học trùng với lớp…”, “Bạn chưa đạt môn tiên quyết…”, “Đợt đăng ký đã đóng”, “Môn này đã có lớp đăng ký”, “Tài khoản đang bị khóa”. Không hiển thị bất kỳ từ nào gợi ý thành công.
- Vượt hạn mức: “Đăng ký này vượt hạn mức 20 tín chỉ. Tổng hiện tại: 19; nếu thêm lớp sẽ là 21.” Sau khi hủy thành công, S-03/S-05 phản ánh tổng mới. Không hiển thị số tín chỉ còn lại; lớp đầy bị từ chối, không đưa vào danh sách chờ.
- Lỗi hệ thống/mạng: “Chưa xác định được kết quả. Mã hỗ trợ: {correlationId}.” Giữ idempotency key của thao tác hiện tại; nút “Thử lại” gửi đúng key. Không tạo key mới đến khi server trả kết quả hoặc người dùng bắt đầu ý định mới.
- QR invalid/stale: tất cả biến thể dùng cùng nội dung “Phiếu không còn hiệu lực hoặc không thể xác minh.” Không phân biệt MAC sai, handle lạ hay version cũ; không render partial data.
- Xác nhận trước mutation nhạy cảm: hủy đăng ký; khóa/mở tài khoản; khóa/mở lớp; đóng sớm đợt; đóng học kỳ. Hộp xác nhận nêu đối tượng, hậu quả và nút xác nhận cụ thể. Không cần confirm cho thao tác xem/lọc/tải.
- Hủy lớp: hộp thoại nêu tên lớp và “Sau khi xác nhận, lớp bị gỡ và chỗ được giải phóng. Nếu đăng ký lớp khác thất bại, lớp này không tự được khôi phục.”
- Khóa lớp: nêu lớp đang có người giữ chỗ (nếu có), rằng enrollment hiện hành không bị xóa, và lớp ngừng nhận đăng ký mới.
- Khóa Sinh viên: nêu enrollment hiện hành vẫn giữ chỗ; tài khoản bị khóa không thể thao tác, kể cả tự hủy.
- Đóng đợt sớm: nêu cả đăng ký mới lẫn hủy bị chặn ngay sau khi đóng.
- Đóng học kỳ: nêu kỳ chuyển sang chỉ đọc và các enrollment còn hiệu lực được chốt thành lịch sử.

### 3.4 Responsive và khả năng tiếp cận

- Mọi luồng chính dùng được tại viewport rộng tối thiểu 360 CSS px. Dải thiết kế: điện thoại 360–767 px, tablet 768–1199 px, desktop từ 1200 px; breakpoint là lựa chọn layout, không phải điều kiện nghiệp vụ.
- Trên điện thoại, bảng thành thẻ xếp dọc; lịch tuần có chế độ danh sách theo ngày; nút hành động chính full-width hoặc sticky cuối màn hình nhưng không che thông báo/nội dung. Không yêu cầu cuộn ngang để tới nút chính.
- Trên desktop, điều hướng ngang/side navigation và bảng có tiêu đề cột. Ở mọi kích thước, trạng thái và hành động gắn với đúng lớp/đợt.
- [Giả định] Theo ASM-17, dùng màu trung tính, tương phản rõ, điều hướng bàn phím, focus ring, label gắn input, lỗi gắn trường, heading theo thứ tự và live region cho thông báo. Không khẳng định đạt chuẩn accessibility chưa được yêu cầu.
- Kiểm chứng màn hình bằng browser acceptance tại 360, 768 và 1280 CSS px trên S-03, S-04, S-05, S-06, S-08, A-02, A-03, A-04, A-05 và V-01; kiểm cả focus/scroll và text tiếng Việt dài.

### 3.5 Câu hỏi còn mở và giả định tạm

| ID | Nguồn | Câu hỏi/giả định tạm | Ảnh hưởng |
|---|---|---|---|
| Q-01 | [Giả định] ASM-08 | Gói vật lý L2 chưa chốt. Thiết kế tạm dùng bundle có manifest học kỳ/phiên bản/checksum, staging và report; Developer Specification chốt CSV/JSON và command cụ thể. | Không chặn UI hay luật; format không được làm mất quan hệ/phạm vi/buổi học/điểm Đạt. |
| Q-02 | [Giả định] ASM-04/05, NFR-11 | Nguồn cung cấp năm nhập học rõ; tiền VND và làm tròn đến đồng gần nhất. | Nếu thiếu năm nhập học thì không hiển thị khoản dự kiến và report lỗi dữ liệu; không tự suy diễn từ MSSV. |
| Q-03 | [Giả định] ASM-12 | Phiếu là PDF tải/in; thương hiệu, kích thước giấy và bố cục cuối chưa chốt. | BA rà S-08/V-01 và chuyển wireframe cho Chủ dự án xem trước khi hoàn thiện kiểu trình bày; trao đổi khách hàng đi qua BA. |
| Q-04 | [Giả định] | Idempotency receipt giữ kết quả đủ 24 giờ kể từ xử lý đầu tiên, chỉ có key/op/result/version và không được dùng làm lịch sử thao tác. | Cho retry sau mất phản hồi; retention cụ thể cần BA/Architect chốt trong Developer Specification nếu muốn retry lâu hơn. |
| Q-05 | [Giả định] ASM-09/11/18 | Thời gian theo Asia/Ho_Chi_Minh, khoảng đợt [start,end), hai buổi chạm biên không xung đột, viewport nhỏ nhất 360 CSS px. | Dùng đúng giả định đã ghi ở BA; đổi sẽ cần cập nhật validation và test biên. |
| Q-06 | [Giả định] ASM-20/21 | Demo trong lab, dữ liệu giả, chưa có yêu cầu nhận diện trường hoặc accessibility/compliance bổ sung. | Không chặn cấu trúc; trước triển khai production hoặc dữ liệu thật cần BA/Architect bổ sung yêu cầu. |

## 4. Ranh giới module, ánh xạ Clean Architecture 4 lớp và REST API

Mỗi module là phần C# độc lập về trách nhiệm trong một app/deploy. PageModel và API Controller chỉ bind/validate cú pháp/chuyển sang use case và dựng response; không chứa luật nghiệp vụ. Các contract/DTO dùng qua biên không lộ EF entity hoặc `DbContext`.

### 4.1 Ánh xạ Modular Monolith sang Clean Architecture 4 lớp

Dự án giữ 8 module dọc để cô lập miền nghiệp vụ và quyền sở hữu dữ liệu, nhưng bên trong tuân thủ nghiêm ngặt **4 lớp Clean Architecture** và **Dependency Rule** (chiều phụ thuộc chỉ hướng vào `Domain` / `CourseReg.Contracts`):

```mermaid
flowchart TB
  subgraph PRES["4. Presentation (src/CourseReg.Web)"]
    RP["Razor Pages (HTML tiếng Việt)"]
    API["REST API Controllers (/api/**) + Swagger UI + ProblemDetails"]
    CR["Program.cs (Composition Root / DI)"]
  end

  subgraph MOD["Bên trong mỗi Module (src/Modules/*)"]
    APP["3. Application (Use cases / Handlers / Ports)"]
    DOM["1. Domain (Rich Entities, Value Objects, Factory Methods, Domain Rules)"]
    INFRA["2. Infrastructure (EF Core, PostgreSQL, Argon2id, JWT, HMAC, PDF/QR)"]
  end

  CTR["CourseReg.Contracts (DTOs, Public Ports, IClock, ITransactionScope, ICreditPolicy)"]

  RP --> APP
  API --> APP
  CR --> INFRA
  CR --> APP
  APP --> DOM
  APP --> CTR
  INFRA --> APP
  INFRA --> DOM
  INFRA --> CTR
```

- `Domain` không tham chiếu `Infrastructure`, `EF Core`, `ASP.NET Core` hay `CourseReg.Web`.
- `Application` chỉ phụ thuộc `Domain` và các port/contract trong `CourseReg.Contracts`.
- `Infrastructure` hiện thực port của `Application`/`Contracts`, chứa EF Core entity configuration và migrations riêng của từng module.
- `Presentation` (`CourseReg.Web`) gồm cả Razor Pages lẫn JSON REST API controllers mỏng, cùng gọi chung use case của module; `Program.cs` làm composition root.

### 4.2 Giao diện công khai của 8 module

| ID/module | Trách nhiệm; dữ liệu sở hữu | Giao diện công khai (tên thao tác → input/output; lỗi) | Được phụ thuộc / không được phụ thuộc |
|---|---|---|---|
| MOD-001 Identity | Xác thực JWT/refresh, trạng thái session, vai trò/scope; sở hữu credential, StudentAccount (MSSV/tên/Khoa/Ngành/Khóa/trạng thái khóa), AdminRoleScope và dữ liệu token digest. | Authenticate(LoginId, Password) → access JWT + refresh cookie/UserView; Refresh(refresh token) → xoay token + access JWT; Logout(sessionId) → revoke family. GetCurrentActor(sessionId) → active account + role/scope hiện hành. GetStudentAccess(studentId) → Active/Locked/NotFound. SearchStudents(actor, query, page) → chỉ MSSV/tên/trạng thái. SetStudentLock(actor,target,locked) → AccountState. | Kiểm session và account ở mọi page/action bảo vệ; nhận ActorContext/port chung và AuditWriter. Không tin role/scope từ JWT; không gọi Registration/Catalog hay trả lịch sử/roster. |
| MOD-002 Catalog | Nạp/đọc dữ liệu L2 chỉ đọc; sở hữu organization, course, scope, term offerings/sections, schedule slots, prerequisite links, passed results, fee rates, import batch/version. | StageAndValidate(bundle) → ValidationReport; Activate(batchId) → DatasetVersion; ListSections(criteria, scope) → SectionList; GetSection(sectionId) → SectionDetails; GetRegistrationFacts(studentId,termId,courseId) → scope/prerequisite/schedule facts. Lỗi BundleInvalid, VersionConflict, DatasetFrozen, NotFound. | Dùng port/contract chung và AuditWriter cho action Admin/ops; chỉ public query/command. Không gọi Web, Registration implementation hoặc sửa enrollment. |
| MOD-003 Periods | Sở hữu AcademicYear, Term state và RegistrationCampaign/target group; quản lý start/end, early close, term lifecycle. | CreateCampaign(actor, term, targets, start, end) → Campaign; CloseCampaignEarly(actor,campaignId) → CampaignState; GetAccessWindow(studentId,termId,now) → CanRegister/CanCancel + reason; CloseTerm(actor,termId) → CloseResult. Lỗi ScopeDenied, InvalidWindow, MissingDataset, PriorTermOpen, AlreadyClosed. | Gọi public ports Identity/Catalog, Registration term-finalizer và AuditWriter. Không truy vấn enrollment tables trực tiếp hay phụ thuộc entity nội bộ module khác. |
| MOD-004 Registration | Chủ sở hữu ghi danh hiện hành, snapshot tổng tín chỉ, registration-set handle/version, idempotency receipts và snapshot cuối kỳ; là cổng duy nhất ghi enrollment. | Register(actor,termId,sectionId,key) → EnrollmentResult/version/credit decision; Cancel(actor,termId,enrollmentId,key) → Result/version/active total; GetCurrentSummary(actor,termId) → CurrentList + currentActiveCredits; FinalizeTerm(termId) → SnapshotSummary. Lỗi Locked, OutsideCampaign, TermClosed, ScopeDenied, PrerequisiteMissing, ScheduleConflict, SameCourse, CreditLimitExceeded, SectionLocked, Full, EnrollmentMissing, KeyConflict. | Dùng public ports Identity account status, Period access, Catalog facts, `CreditPolicy` và contract audit nếu cần. Chịu transaction/lock/snapshot/read model; không để UI/Fees/Docs ghi DB trực tiếp; không gọi PDF/QR. |
| MOD-005 Fees | Tính khoản dự kiến riêng từng môn; sở hữu calculator/công thức và quy ước tiền, không sở hữu biểu giá gốc L2. | QuoteCourse(studentId,termId,courseId) → CourseFeeQuote(amount,currency,formulaVersion); lỗi MissingRate, MissingEntryYear, InvalidStudyYear. | Đọc StudentFeeFacts từ Identity và FeeInputs từ Catalog qua port. Không gọi Registration để quyết định quyền, không tạo invoice/payment hoặc tổng học kỳ. |
| MOD-006 Documents/QR | Xuất PDF lịch/phiếu và public verification; sở hữu token format/key id/verification projection. | ExportSchedule(actor,termId) → PdfFile; ExportCertificate(actor,termId) → PdfFile; VerifyQr(token,now) → Valid(allowlist,lookedUpAt) hoặc InvalidGeneric. Lỗi NoCurrentEnrollment, InvalidQrGeneric, ExportFailed. | Đọc current enrollment qua Registration, profile/facts qua Identity, section/schedule qua Catalog. Không sửa enrollment, không nhận lookup theo MSSV, không gọi auth session cho public verify. |
| MOD-007 Audit | Lưu audit Admin append-only và structured operational logging/retention; không sở hữu lịch sử học vụ. | WriteCommittedAdminAction(actor,action,target,outcome,correlationId) trong transaction mutation; WriteFailedAdminAction(...) sau rollback; PurgeExpired(beforeUtc) → count. Lỗi AuditWriteFailed, RetentionCommandFailed. | Chỉ nhận contract sự kiện/port chung; không gọi ngược các module nghiệp vụ, không lưu raw payload/password/token hoặc event đăng ký/hủy của SV. |
| MOD-008 CreditPolicy | Sở hữu hợp đồng policy và luật thuần REQ-CREDIT-01; không sở hữu dữ liệu ghi danh hoặc transaction. | Evaluate(currentActiveCredits, requestedSectionCredits) → CreditDecision(accepted, projectedActiveCredits, reason); lỗi input không hợp lệ. Cho phép tổng ≤20, từ chối tổng >20; không nhận học lực/ngoại lệ cá nhân. | Không phụ thuộc DB, Enrollment, Identity hay Web. Mảng 1 sở hữu implementation và contract trong `CourseReg.Contracts/CreditPolicy`; MOD-004 gọi contract, không sửa/chép luật. |

**Quy ước kết quả giao diện :** module trả mã lỗi ổn định + trường có thể hiển thị; lớp Web ánh xạ mã sang câu tiếng Việt đã nêu ở 3.3, còn lớp REST API ánh xạ sang HTTP status code chuẩn kèm `ProblemDetails` (RFC 9457). Không trả stack trace/SQL/secret cho browser hoặc API client. Cross-module chỉ qua public ports; composition root ở app host nối implementation.

### 4.3 Hợp đồng REST API, Swagger UI và ProblemDetails (RFC 9457)

Lớp REST API (`/api/**`) đặt tại `src/CourseReg.Web/Api/`, dùng Controller-based API, tái sử dụng trực tiếp các use case của 8 module (không nhân bản luật nghiệp vụ). Tài liệu OpenAPI/Swagger UI bật ở `/swagger` với cấu hình **JWT Bearer Authorize** để thử nghiệm trực tiếp; lỗi trả theo chuẩn `ProblemDetails` / `ValidationProblemDetails` (RFC 9457) kèm `correlationId`.

| Nhóm | Method & Route | Quyền | Thành công | Lỗi chính |
|---|---|---|---|---|
| Auth | `POST /api/auth/login` | Public | `200 OK` (access JWT + refresh token) | `400`, `401` |
| Auth | `POST /api/auth/refresh` | Public (refresh token hợp lệ) | `200 OK` (cặp token mới) | `400`, `401` |
| Auth | `POST /api/auth/logout` | Đã đăng nhập | `204 No Content` | `401` |
| Sections & Fees | `GET /api/terms/{termId}/sections` (lọc, phân trang) | Student / Admin (theo scope) | `200 OK` | `400`, `401`, `403` |
| Sections & Fees | `GET /api/sections/{sectionId}` | Student / Admin (theo scope) | `200 OK` | `401`, `403`, `404` |
| Sections & Fees | `GET /api/terms/{termId}/courses/{courseId}/fee-quote` | Student | `200 OK` | `401`, `403`, `404` |
| Registration | `GET /api/terms/{termId}/registrations/current` | Student | `200 OK` (list + `currentActiveCredits`) | `401`, `403` |
| Registration | `POST /api/terms/{termId}/registrations` | Student | `201 Created` | `400`, `401`, `403`, `404`, `409` |
| Registration | `DELETE /api/terms/{termId}/registrations/{enrollmentId}` | Student (chính chủ) | `204 No Content` | `401`, `403`, `404`, `409` |
| History | `GET /api/history/terms/{termId}` | Student (chính chủ) | `200 OK` | `401`, `403`, `404` |
| Documents / QR | `GET /api/terms/{termId}/documents/schedule.pdf` | Student | `200 OK` (`application/pdf`) | `401`, `403`, `404` |
| Documents / QR | `POST /api/terms/{termId}/documents/certificate` | Student | `201 Created` (PDF hoặc metadata + token QR) | `401`, `403`, `409` |
| Documents / QR | `GET /api/verify/{token}` | Public (anonymous, `no-store`) | `200 OK` (allowlist hiện hành) | `404` / generic invalid |
| Admin Periods | `GET /api/admin/terms/{termId}/campaigns` | FacultyAdmin / SystemAdmin | `200 OK` | `401`, `403` |
| Admin Periods | `POST /api/admin/campaigns` | FacultyAdmin / SystemAdmin | `201 Created` | `400`, `401`, `403`, `409` |
| Admin Periods | `POST /api/admin/campaigns/{campaignId}/close` | FacultyAdmin / SystemAdmin | `200 OK` | `401`, `403`, `404`, `409` |
| Admin Periods | `POST /api/admin/terms/{termId}/close` | SystemAdmin | `200 OK` | `401`, `403`, `404`, `409` |
| Admin Sections | `GET /api/admin/sections` (phân trang, tổng hợp chỗ) | FacultyAdmin / SystemAdmin | `200 OK` | `401`, `403` |
| Admin Sections | `PATCH /api/admin/sections/{sectionId}/control` | FacultyAdmin (trong scope) / SystemAdmin | `200 OK` | `400`, `401`, `403`, `404`, `409` |
| Admin Students | `GET /api/admin/students` (tìm theo MSSV, phân trang) | FacultyAdmin / SystemAdmin | `200 OK` (chỉ MSSV/tên/trạng thái) | `401`, `403` |
| Admin Students | `PATCH /api/admin/students/{studentId}/lock` | FacultyAdmin (trong scope) / SystemAdmin | `200 OK` | `400`, `401`, `403`, `404` |

- Request thiếu token/token sai/hết hạn/revoked trả `401 Unauthorized`; request đã xác thực nhưng sai vai trò hoặc ngoài phạm vi Khoa trả `403 Forbidden`.
- Dữ liệu seed mẫu mặc định khi `docker compose up` ở dev/demo phải là dữ liệu giả thực tế tối thiểu **≥ 3 Khoa/Ngành (tương đương nhóm), ≥ 5 học phần/lớp học phần, ≥ 10 tài khoản Sinh viên** cùng các tài khoản Admin demo (không dùng kiểu chuỗi `"test1"`).

## 5. Mô hình dữ liệu và toàn vẹn

### 5.1 Thực thể và quan hệ

| Thực thể / chủ sở hữu | Trường chính và quan hệ | Quy tắc |
|---|---|---|
| SchoolYear, AcademicTerm — MOD-003 | AcademicTerm → một SchoolYear; term code HK1/HK2; khóa nghiệp vụ là SchoolYear + term code. | Unique(SchoolYear, term code); term có trạng thái registration-open/closed; chỉ kỳ đã đóng mới cho mở đăng ký kỳ kế tiếp. |
| Faculty, Major, Cohort — MOD-002 | Major thuộc Faculty; Cohort có mã và năm nhập học. | Một SV có một Khoa, một Ngành chính, một Khóa tuyển sinh; dữ liệu thuộc gói L2. |
| StudentAccount, AdminAccount/RoleScope — MOD-001 | SV gắn Major, Cohort, trạng thái khóa; Admin có role + scope Khoa hoặc toàn trường. | Không CRUD tài khoản/role Admin; quyền Admin Khoa giới hạn ở Khoa được cấp. |
| AuthSession / RefreshToken — MOD-001 | AuthSession chứa user, family/session ID, created/last-used, idle/absolute expiry, revoked-at/reason. RefreshToken chứa session/family, SHA-256 digest, issued/expiry, consumed-at và replaced-by; mỗi lần xoay thêm token mới. | Không lưu raw refresh token. Unique digest; digest token đã dùng được giữ tới khi family hết hạn để nhận replay. Tạo/consume/revoke được transaction hóa; lifetime vẫn là access 15 phút, refresh idle 7 ngày và absolute 30 ngày theo ADR-05. |
| L2ImportBatch — MOD-002 | Học kỳ, source version, checksum, trạng thái staged/active/rejected, validation summary. | Unique kỳ + source version; batch staged không đọc như dữ liệu vận hành; chỉ activate toàn bộ khi validation sạch. |
| CourseIdentity, TermCourseOffering — MOD-002 | CourseIdentity ổn định theo mã môn; offering gắn học kỳ, tên/tín chỉ và prerequisites. | Prerequisite trỏ course identity và chỉ thỏa bởi kết quả Đạt ở kỳ trước. |
| CourseScope — MOD-002 | Offering/course → một hoặc nhiều phạm vi loại Trường/Khoa/Ngành. | Tập phạm vi hợp; lớp thừa hưởng phạm vi môn, không có scope riêng theo lớp. |
| Section, SectionSchedule — MOD-002 | Section thuộc offering; mã lớp, giảng viên, phòng, sức chứa; nhiều schedule slot theo thứ/giờ bắt đầu/kết thúc. | L2 fields read-only; mỗi slot có end > start; mọi slot tham gia hiển thị và kiểm tra trùng. |
| PassedCourse — MOD-002 | Student + CourseIdentity + AcademicTerm đã Đạt. | Không có bản ghi = chưa Đạt; bản ghi của chính kỳ đang đăng ký không thỏa. |
| FeeRate — MOD-002 | SchoolYear, đơn giá tín chỉ VND, source version. | Một giá gốc dùng chung trường cho mỗi niên khóa; không chỉnh ở UI Admin. |
| RegistrationCampaign, CampaignTarget — MOD-003 | Campaign gắn một AcademicTerm và nhiều cặp Major + Cohort; start/end, đóng sớm. | Nhóm được chọn rõ; một nhóm có thể có đợt sau; khoảng [start,end) theo giả định BA. |
| SectionRegistrationControl — MOD-004 | SectionId, accepting-enrollments flag, updated-by/time. | Trạng thái vận hành do CourseReg sở hữu; khóa lớp không xóa enrollment, không giảm số đã dùng. |
| Enrollment — MOD-004 | Student + AcademicTerm + CourseIdentity + Section + created-at. Chỉ lưu ghi danh hiện hành. | Unique(Student, Term, CourseIdentity) và unique(Student, Term, Section); hủy xóa dòng hiện hành. Như vậy không lưu chuỗi thao tác hủy/đăng ký. |
| CurrentCreditSummary — MOD-004 read model | Student + Term; `currentActiveCredits` là tổng số tín chỉ của các Enrollment hiện hành cùng kỳ, lấy từ Section/TermCourseOffering thuộc MOD-002. Không lưu bộ đếm tín chỉ độc lập. | Cùng snapshot transaction khi đăng ký; read model dùng để hiển thị S-03/S-05. Không nhận số từ client, không tính “còn lại”, không xét học lực; sau hủy tổng giảm theo enrollment còn hiệu lực. |
| RegistrationSet — MOD-004 | Student + Term, opaque handle random 128-bit, integer version. | Unique(Student,Term), unique(handle); version tăng đúng một lần cho mutation đổi danh sách đã commit; giữ handle/version cả khi danh sách rỗng để thu hồi QR cũ. |
| IdempotencyReceipt — MOD-004 | Student/actor scope, operation key, request fingerprint, result code/reference, registration version, expiry. | Unique(actor, key); chỉ giữ thông tin tối thiểu để retry cùng thao tác; không phải lịch sử nghiệp vụ và không chứa payload học vụ. [Giả định] retention 24 giờ (Q-04). |
| TermHistory / FinalEnrollmentSnapshot — MOD-004 | Snapshot gắn Student + Term và các lớp hiện hành tại thời điểm đóng; copy mã/tên môn, mã lớp, tín chỉ và lịch cần để đọc lịch sử lâu dài. | Unique(Student,Term); tạo header/detail chỉ khi có ít nhất một enrollment. Snapshot immutable, không phụ thuộc audit 90 ngày. |
| AdminAuditEvent — MOD-007 | Actor, UTC time, action, target type/id, outcome, correlation id. | Append-only qua UI; index thời gian để purge quá 90 ngày; không có action đăng ký/hủy thành công của SV. |

### 5.2 Chỉ mục và ràng buộc truy vấn then chốt

- Unique indexes: AcademicTerm(SchoolYearId, Code); CourseIdentity(Code); Section(TermOfferingId, Code); CampaignTarget(CampaignId, MajorId, CohortId); AuthSession(SessionId); RefreshToken(TokenDigest); RegistrationSet(StudentId, TermId); RegistrationSet(Handle); Enrollment(StudentId, TermId, CourseIdentityId); Enrollment(StudentId, TermId, SectionId); snapshot(StudentId, TermId); receipt(ActorId, IdempotencyKey).
- Index danh sách lớp: Section(TermOfferingId, CourseId, Code); CourseOffering(TermId, CourseCode); CourseScope(ScopeType, ScopeId, CourseId); SectionSchedule(SectionId, DayOfWeek, StartTime); CampaignTarget(MajorId, CohortId, CampaignId); RegistrationCampaign(TermId, StartsAt, EndsAt).
- Index ghi danh/sức chứa/lịch: Enrollment(StudentId, TermId, SectionId), Enrollment(StudentId, TermId, CourseIdentityId) và Enrollment(SectionId) cho COUNT chỗ; SectionSchedule(SectionId, DayOfWeek, StartTime, EndTime); PassedCourse(StudentId, CourseIdentityId, TermId); CoursePrerequisite(CourseIdentityId, PrerequisiteCourseId). Truy vấn lịch lấy lớp của một SV/kỳ và lookup prerequisite theo index.
- Index Admin: SectionRegistrationControl(SectionId); AdminAuditEvent(CreatedAtUtc), AdminAuditEvent(TargetType, TargetId, CreatedAtUtc); StudentAccount(FacultyId, StudentCode) và StudentAccount(StudentCode) unique.
- Foreign keys giữ đúng term/course/section/student/snapshot; CHECK cho capacity > 0, credits > 0, fee rate ≥ 0, start < end, term code thuộc HK1/HK2, version ≥ 0. Không dùng cascade delete để làm mất enrollment/snapshot học vụ.
- Số chỗ còn là capacity − COUNT(Enrollment hiện hành theo Section); không lưu bộ đếm độc lập để tránh drift. Giới hạn tối đa được bảo đảm bằng transaction/row lock và constraint nghiệp vụ, không dựa vào cache.

### 5.3 Tính đúng đắn khi tranh chấp đồng thời

- Mỗi Register/Cancel chạy trong một PostgreSQL transaction và dùng idempotency key. Khóa theo thứ tự cố định: hàng StudentAccount (qua port của MOD-001) → AcademicTerm/Campaign (MOD-003) → SectionRegistrationControl (MOD-004) → enrollment/set version. Các mutation Admin chỉ khóa hàng thuộc chính module, không lấy khóa ngược thứ tự.
- Sau khi lấy khóa, service kiểm lại tài khoản, kỳ, đợt/nhóm, dữ liệu scope, lớp mở, tiên quyết, cùng môn, lịch và sức chứa. Đối với add, khóa SectionRegistrationControl trước COUNT; hai request tranh chỗ cuối trên cùng Section phải tuần tự hóa, chỉ một request có thể insert.
- Student lock bao trùm việc đọc tổng tín chỉ hiện hành, gọi `CreditPolicy`, kiểm các luật còn lại và ghi Enrollment. Yêu cầu đồng thời thứ hai thấy commit thứ nhất rồi đánh giá lại; không thể cộng dồn vượt 20, trùng lịch hoặc thêm lớp cùng môn. DB unique constraint là lớp bảo vệ cuối cùng cho uniqueness, còn hạn mức được tuần tự hóa bằng student lock.
- Admin khóa lớp/tài khoản/đợt và Student action giao nhau theo cùng hàng khóa: request thắng khóa trước được đánh giá trước; request sau kiểm lại trạng thái mới và bị từ chối nếu không còn hợp lệ.
- Insert/delete Enrollment, tăng RegistrationSet.Version và lưu IdempotencyReceipt cùng transaction. Failure trước commit rollback cả ba; response mất sau commit được retry cùng key và nhận receipt/version cũ; no-op/failed không tăng version.
- CloseTerm khóa term, gọi Registration.FinalizeTerm và đổi trạng thái kỳ trong cùng transaction. Registration không nhận ghi mới sau khi thấy kỳ closed; lỗi snapshot rollback cả snapshot lẫn trạng thái đóng. PostgreSQL thật là môi trường bắt buộc cho race/locking acceptance theo ADR-11.

## 6. Thiết kế lớp hướng đối tượng, Design Patterns và UML

### 6.1 Nguyên tắc Rich Domain Model và đóng gói (Encapsulation)

- Các thực thể cốt lõi ở tầng `Domain` phải tự bảo vệ bất biến nghiệp vụ (invariant), không viết thành class chỉ chứa getter/setter công khai:
  - Thuộc tính dùng `private set` hoặc `init`.
  - Constructor `private` (cho phép EF Core gọi qua reflection) và tạo mới qua **factory method** `static Create(...)` kiểm tra đầu vào hợp lệ.
  - Hành vi chuyển trạng thái đóng gói ngay trên entity và ném `DomainException`/`InvalidOperationException` hoặc trả `OperationResult` khi trạng thái hiện tại không cho phép (ví dụ: `AcademicTerm.Close(...)`, `RegistrationCampaign.CloseEarly(...)`, `RegistrationSet.BumpVersion()`, `AuthSession.ConsumeAndRotate(...)`, `AuthSession.RevokeFamily(...)`, `SectionRegistrationControl.Lock(...)` / `Unlock(...)`, `Enrollment.Create(...)`).
- Các khái niệm miền có quy tắc đơn vị/ràng buộc được tách thành **Value Objects** bất biến để tránh Primitive Obsession: `Credits`, `Money` (VND, làm tròn đồng), `TimeRange` / `ScheduleSlot` (tự bảo đảm `End > Start` và `OverlapsWith`), `HalfOpenWindow` (`[Start, End)`), `QrTokenPayload`.
- Ưu tiên composition: Use case service nhận các port nhỏ qua constructor; domain policy/rule là dependency được inject, không kế thừa service base có business behavior.
- Razor PageModel và REST API Controller không truy cập repository, không tính fee, không tự đếm chỗ và không quyết định quyền.
- EF Core entity mapping/migration nằm trong `Infrastructure` của module sở hữu dữ liệu. Module khác chỉ nhận DTO/port; composition root đăng ký implementation. Một database không đồng nghĩa được truy cập bảng module khác tùy ý.

### 6.2 Các lớp lõi trong từng module

| Module | Lớp / quan hệ | Trách nhiệm |
|---|---|---|
| MOD-001 Identity | `AuthController` / `LoginPageModel` / `RefreshHandler` / `LogoutHandler` → `AuthenticateUser` / `RefreshFamily` / `LogoutFamily`; Entities: `AuthSession`, `RefreshToken`, `StudentAccount` (có factory `Create`, `Lock`, `Unlock`, `ConsumeAndRotate`, `RevokeFamily`); `JwtIssuer` / `JwtCookieWriter`; `Argon2idPasswordHasherAdapter`; `AdminScopeAuthorizer`. | Page/controller chỉ bind và áp antiforgery (khi dùng cookie). Access JWT có `sub`, `sid`, `jti`; không chứa role/scope làm nguồn quyền. Adapter dùng Argon2id `65536 KiB / 3 / 2`; authorizer kiểm session/account và đọc quyền hiện hành; account operations ghi audit. |
| MOD-002 Catalog | `L2BundleReader` (Adapter CSV/JSON → DTO trung lập) → `BundleValidator` → `StagingRepository` → `CatalogActivator`; Entities: `L2ImportBatch` (`Create`, `MarkActivated`, `Reject`), `TermCourseOffering`, `Section`, `ScheduleSlot`; `CatalogQueryService`; `CourseScopeResolver`. | Reader chuyển format vật lý thành DTO trung lập; validator kiểm liên kết/độ đủ; activator publish nguyên batch; query service cung cấp dữ kiện read-only. |
| MOD-003 Periods | Entities: `AcademicTerm` (`Create`, `Close`), `RegistrationCampaign` (`Create`, `CloseEarly`, `IsOpenAt`); `HalfOpenWindow` (Value Object); `CampaignPolicy`; `PeriodManagementService`; `TermLifecycleService`; `TermClosureCoordinator`. | Kiểm scope/khung giờ/dataset; đóng sớm; orchestration đóng kỳ trong transaction và gọi public `FinalizeTerm` port của MOD-004. |
| MOD-004 Registration | Entities: `Enrollment` (`Create`), `RegistrationSet` (`Create`, `BumpVersion`), `SectionRegistrationControl` (`Create`, `Lock`, `Unlock`), `TermHistory`; `IRegistrationRule` (Strategy/Specification: `AccountActiveRule`, `CampaignWindowRule`, `CourseScopeRule`, `PrerequisiteRule`, `SameCourseRule`, `ScheduleConflictRule`, `CapacityRule`, `CreditLimitRule`); `RegistrationService`; `RegistrationPolicy`; `CreditSnapshotReader`; `CurrentRegistrationQuery`; `IdempotencyStore`; `FinalEnrollmentSnapshotter`. | `RegistrationService` là cổng duy nhất thay enrollment. Transaction khóa Student trước Section, lấy snapshot tín chỉ, chạy tập luật `IRegistrationRule` (bao gồm adapter gọi `ICreditPolicy`), rồi ghi hoặc từ chối. |
| MOD-005 Fees | `IFeeFormulaStrategy` (Strategy) + `StandardCohortFeeStrategy`; `FeeCalculator`; `CohortYearResolver`; `Money` (Value Object); `FeeQuoteQuery`. | Tính công thức baseline từ tín chỉ × giá niên khóa × (1 + 0,1 × năm Khóa); không cộng tổng kỳ và không quyết định quyền đăng ký. |
| MOD-006 Documents/QR | `QrTokenFactory` (Factory) + `QrTokenService`; `SchedulePdfService`; `RegistrationCertificateService`; `QrVerificationService`; `VerificationProjectionBuilder`; `QrTokenPayload` (Value Object). | Dựng PDF từ projection hiện hành; tạo/ký token `handle.version.exp.key_id.mac` bằng HMAC với `key_id` và hạn `exp`; verify MAC constant-time, `exp` và `version`; projection chỉ xuất allowlist. |
| MOD-007 Audit | Entity: `AdminAuditEvent` (`Create`); `AdminAuditWriter`; `OperationalLogAdapter`; `AuditRetentionCommand`. | Ghi audit cùng transaction mutation Admin; khi mutation thất bại ghi bằng transaction riêng sau rollback; redaction; retention command chạy có kiểm soát. |
| MOD-008 CreditPolicy | `ICreditPolicy` contract; `CreditPolicy` pure implementation; `CreditDecision` / `CreditLimitExceeded` result. | Nhận current active credits và số tín chỉ lớp yêu cầu; quyết định chính xác tổng ≤20, trả projected total và reason. Không query DB, không lock/transaction, không biết user role/GPA, không sửa Enrollment. |

### 6.3 Design Patterns áp dụng ngay trong baseline

| Design Pattern | Nơi áp dụng cụ thể | Lý do chọn |
|---|---|---|
| **Factory Method** | `AcademicTerm.Create`, `RegistrationCampaign.Create`, `Enrollment.Create`, `RegistrationSet.Create`, `AuthSession.Create`, `QrTokenFactory` | Ngăn tạo đối tượng ở trạng thái không hợp lệ (ví dụ `Guid.Empty`, `End <= Start`, thiếu khoa với `FacultyAdmin`); tập trung logic tạo token QR có `exp` và HMAC. |
| **Strategy / Specification** | `IRegistrationRule` (gồm các luật phạm vi, tiên quyết, trùng lịch, cùng môn, sức chứa, hạn mức tín chỉ) và `IFeeFormulaStrategy` | Cho phép thêm/sửa và unit-test từng luật đăng ký hoặc công thức phí độc lập mà không phình `if/else` trong `RegistrationService`/`FeeCalculator`. |
| **Adapter** | `Argon2idPasswordHasherAdapter` (bọc thư viện Argon2id sau `IPasswordHasher<TUser>`), `IL2BundleSource` (chuyển gói CSV/JSON thành DTO trung lập) | Cô lập phụ thuộc bên thứ ba và định dạng ngoài; thay package/nguồn dữ liệu không phải sửa domain. |
| **Decorator / Middleware** *(hạ tầng .NET)* | `CorrelationIdMiddleware`, `SecurityHeadersMiddleware`, pipeline authorization/antiforgery, DI container | Tách cross-cutting concerns (correlation id, security headers, logging) khỏi PageModel và API Controller. |

### 6.4 Sơ đồ lớp tầng Domain (Class Diagram)

```mermaid
classDiagram
  class AcademicTerm {
    +Guid Id
    +Guid SchoolYearId
    +TermCode Code
    +TermStatus Status
    +DateTimeOffset? ClosedAtUtc
    +Create(schoolYearId, code)$ AcademicTerm
    +Close(nowUtc) void
    +EnsureOpen() void
  }

  class RegistrationCampaign {
    +Guid Id
    +Guid TermId
    +HalfOpenWindow Window
    +bool IsClosedEarly
    +Create(termId, window, targets)$ RegistrationCampaign
    +IsOpenAt(instantUtc) bool
    +CloseEarly(nowUtc) void
  }

  class HalfOpenWindow {
    <<value object>>
    +DateTimeOffset StartUtc
    +DateTimeOffset EndUtc
    +Create(startUtc, endUtc)$ HalfOpenWindow
    +Contains(instantUtc) bool
  }

  class StudentAccount {
    +Guid Id
    +string StudentCode
    +Guid FacultyId
    +Guid MajorId
    +Guid CohortId
    +bool IsLocked
    +Lock() void
    +Unlock() void
    +EnsureActive() void
  }

  class AuthSession {
    +Guid Id
    +Guid UserId
    +DateTimeOffset IdleExpiresAtUtc
    +DateTimeOffset AbsoluteExpiresAtUtc
    +DateTimeOffset? RevokedAtUtc
    +Create(userId, nowUtc, idleTtl, absTtl)$ AuthSession
    +ConsumeAndRotate(oldDigest, newDigest, nowUtc) RefreshToken
    +RevokeFamily(nowUtc, reason) void
  }

  class RefreshToken {
    +Guid Id
    +Guid SessionId
    +string TokenDigest
    +DateTimeOffset? ConsumedAtUtc
    +Create(sessionId, digest, expiresAtUtc)$ RefreshToken
    +Consume(nowUtc) void
  }

  class SectionRegistrationControl {
    +Guid SectionId
    +bool IsAcceptingEnrollments
    +Create(sectionId)$ SectionRegistrationControl
    +Lock(actorId, nowUtc) void
    +Unlock(actorId, nowUtc) void
  }

  class Enrollment {
    +Guid Id
    +Guid StudentId
    +Guid TermId
    +Guid CourseIdentityId
    +Guid SectionId
    +DateTimeOffset CreatedAtUtc
    +Create(studentId, termId, courseId, sectionId, nowUtc)$ Enrollment
  }

  class RegistrationSet {
    +Guid Id
    +Guid StudentId
    +Guid TermId
    +string Handle
    +int Version
    +Create(studentId, termId, handle)$ RegistrationSet
    +BumpVersion() int
  }

  class Credits {
    <<value object>>
    +int Value
    +Create(value)$ Credits
  }

  class Money {
    <<value object>>
    +decimal AmountVnd
    +FromRoundedVnd(rawAmount)$ Money
  }

  class ScheduleSlot {
    <<value object>>
    +DayOfWeek Day
    +TimeOnly Start
    +TimeOnly End
    +Create(day, start, end)$ ScheduleSlot
    +OverlapsWith(other) bool
  }

  class IRegistrationRule {
    <<interface>>
    +Evaluate(context) RuleOutcome
  }

  class ICreditPolicy {
    <<interface>>
    +Evaluate(currentActiveCredits, requestedCredits) CreditDecision
  }

  AcademicTerm "1" --> "*" RegistrationCampaign : has
  RegistrationCampaign *-- HalfOpenWindow
  AuthSession "1" --> "*" RefreshToken : rotates
  RegistrationSet "1" --> "*" Enrollment : versions
  IRegistrationRule <|.. CourseScopeRule
  IRegistrationRule <|.. PrerequisiteRule
  IRegistrationRule <|.. ScheduleConflictRule
  IRegistrationRule <|.. CapacityRule
  IRegistrationRule <|.. CreditLimitRule
  CreditLimitRule --> ICreditPolicy : delegates
  ScheduleConflictRule ..> ScheduleSlot : checks
  Enrollment ..> Credits : counts
```

### 6.5 Sơ đồ trạng thái các thực thể có vòng đời (State Diagram)

```mermaid
stateDiagram-v2
  state "AcademicTerm" as Term {
    [*] --> TermOpen : Create()
    TermOpen --> TermClosed : Close()
    TermClosed --> [*]
  }

  state "RegistrationCampaign" as Camp {
    [*] --> CampActive : Create()
    CampActive --> CampClosedEarly : CloseEarly()
    CampActive --> CampEnded : now >= EndUtc
    CampClosedEarly --> [*]
    CampEnded --> [*]
  }

  state "AuthSession" as Sess {
    [*] --> SessActive : Create()
    SessActive --> SessActive : ConsumeAndRotate()
    SessActive --> SessRevoked : Logout / Lock / PasswordChange / Replay
    SessActive --> SessExpired : idle or absolute expiry
    SessRevoked --> [*]
    SessExpired --> [*]
  }
```

### 6.6 Điểm mở rộng cho FUT-01..05

| Thay đổi dự báo | Điểm mở rộng/pattern | Chỉ dấu thiết kế đang dùng sai |
|---|---|---|
| FUT-01 — đồng bộ L2 thường xuyên [Giả định] | Adapter: thêm nguồn/transport implement IL2BundleSource; BundleValidator và atomic CatalogActivator giữ nguyên. Chỉ thêm workflow retry nếu BA chốt semantics offline/version. | Provider/API của L2 rò vào domain; live-sync âm thầm sửa dataset kỳ đang chạy; import một phần được nhìn thấy. |
| FUT-02 — đổi giá/hệ số/công thức [Giả định] | Strategy theo FeeFormulaVersion chỉ khi cần nhiều công thức hiệu lực; FeeCalculator giữ orchestration, dữ liệu giá vẫn từ Catalog. | Nhiều if theo năm rải ở UI/module khác; công thức mới làm đổi hồi tố số đã xem mà không có semantics; thêm rule engine tổng quát cho một công thức. |
| FUT-03 — payment/debt [Giả định] | Tách module Payments với port PaymentEligibility; Fees cung cấp quote và Registration gọi gate trước mutation nếu BA yêu cầu. | Registration tự tạo transaction/thu tiền; payment status trộn với FeeRate; cổng thanh toán làm chậm/lỗi mà không có trạng thái và retry đã chốt. |
| FUT-03 — đổi mức trần/tạo hạn mức theo nhóm [Giả định] | Luật mức trần hiện hành nằm trong MOD-008; nếu có yêu cầu mức theo nhóm, đổi contract/facts ở CreditPolicy và Registration theo CR nghiệp vụ mới. | Không đưa mức trần vào UI, không thêm ngoại lệ trước khi có baseline mới; mọi quyết định vẫn phải dùng snapshot trong transaction. |
| FUT-03 — ngoại lệ học vụ cá nhân [Giả định] | Tách EligibilityException data/authorization port; RegistrationPolicy hợp nhất rule đã duyệt với dữ kiện chuẩn. | Admin Khoa tự tạo ngoại lệ ngoài quyền; ngoại lệ ghi đè mọi prerequisite/scope mà không audit/reason. |
| FUT-04 — hạn QR/hạn người xem [Giả định] | Policy/Strategy xác định validity/access trước VerificationProjectionBuilder; token/version và allowlist vẫn giữ nguyên. Nếu cần người nhận đăng nhập thì dùng Identity qua port. | Verify MAC trực tiếp dựng payload; hết hạn/đối tượng xem kiểm riêng từng page; response invalid khác nhau làm lộ handle/PII. |
| FUT-05 — nhiều nguồn identity [Giả định] | Adapter sau AuthenticateUser chuyển principal thành ActorContext nội bộ; provisioning/scope mapping vẫn do Identity chịu trách nhiệm. | Claim bên ngoài tự quyết định department scope hoặc service nghiệp vụ gọi trực tiếp IdP SDK. |

## 7. Luồng then chốt và đường lỗi

### 7.1 Đăng nhập, làm mới và thu hồi token

Route/page của luồng đăng nhập thuộc MOD-001 Identity; route xác minh QR ở mục 7.6 là public độc lập. Lifetime và chính sách token giữ nguyên ADR-05.

- `GET/POST /dang-nhap` (Razor) và `POST /api/auth/login` (REST API): POST Razor/cookie cần antiforgery. Khi thông tin đúng và tài khoản active, tạo session/family; phát access JWT 15 phút và refresh token opaque ngẫu nhiên tối thiểu 256 bit. Với Razor/browser, cookie access `cr_access` và cookie refresh `cr_refresh` đều host-only (không đặt `Domain`), `HttpOnly`, `Secure`, `SameSite=Strict`; access cookie `Path=/`, refresh cookie `Path=/auth/refresh`. Access cookie `Expires` cùng JWT; refresh cookie `Expires` ở absolute expiry 30 ngày, trong khi server vẫn kiểm idle expiry 7 ngày. Với `/api/auth/login`, API trả thêm access/refresh token trong JSON body để Swagger UI hoặc API client dùng `Authorization: Bearer <access JWT>`. Không đưa token vào localStorage/sessionStorage của trình duyệt.
- `POST /auth/refresh` (cookie + antiforgery) và `POST /api/auth/refresh` (REST API JSON): client browser dùng single-flight giữa các tab. Trong transaction, Identity khóa family/session và token hiện hành, xác nhận account active, chưa revoke, chưa consumed và chưa hết idle/absolute expiry; đánh dấu token cũ đã tiêu thụ, tạo token ngẫu nhiên mới và chỉ lưu SHA-256 digest. Idle expiry được gia hạn 7 ngày nhưng không vượt absolute expiry 30 ngày. Phát access JWT mới 15 phút và refresh token mới; family/session id và absolute expiry không đổi.
- Digest của token đã tiêu thụ được giữ đến khi family hết hạn. Nếu token đã tiêu thụ bị gửi lại, Identity đánh dấu family revoked và yêu cầu đăng nhập lại. Token sai/hết hạn/revoked không tạo token mới; với browser thì xóa cookie và chuyển về `/dang-nhap`, với API thì trả `401 Unauthorized` dạng `ProblemDetails`.
- `POST /dang-xuat` (cookie + antiforgery) và `POST /api/auth/logout`: revoke family hiện tại phía server rồi xóa cả hai cookie (nếu có). Khóa tài khoản hoặc đổi mật khẩu revoke mọi family của tài khoản.
- JWT ký RS256; `kid` chọn khóa xác minh. Private key nằm ngoài DB và container image; public key cũ chỉ được giữ tới hết thời hạn access JWT đã phát bằng key đó. JWT chỉ mang subject, session id, token id và claim kỹ thuật cần xác thực.
- Mọi page/handler/API endpoint được bảo vệ xác minh JWT (từ `Authorization: Bearer` trên `/api/**` hoặc từ `cr_access` cookie), session chưa revoke và account còn active; role/department scope được đọc từ trạng thái hiện hành phía server trước khi truy cập object. Không đủ xác thực trả `401`; đủ xác thực nhưng sai quyền/ngoài scope trả `403`. Khi access hết hạn, client gọi refresh rồi lặp lại request phù hợp. V-01 và `/api/verify/{token}` không dùng token đăng nhập này.

**Sequence thành công:**

    Browser → POST /dang-nhap + antiforgery → Identity verify Argon2id/account
    Identity → PostgreSQL: tạo AuthSession/family + digest refresh token
    Identity → Browser: access JWT 15 phút + refresh cookie
    Browser → page được bảo vệ: JWT cookie
    Middleware → Identity: validate signature/issuer/audience/expiry + session/account active
    Middleware → server authorization: đọc role/scope hiện hành → cho phép/deny

**Sequence refresh/replay:**

    Browser → POST /auth/refresh + refresh cookie + antiforgery
    Identity → PostgreSQL transaction: khóa family + token, consume cũ, insert digest mới, cập nhật idle expiry
    Identity → Browser: access JWT mới + refresh cookie mới
    Nếu digest đã consumed được dùng lại: revoke family → xóa cookie → yêu cầu đăng nhập lại

### 7.2 Đăng ký một lớp

Sequence cho SCN-01/02/03/05/06/07/08/10/12/15/18; khóa/idempotency theo ADR-03. Mảng 3 sở hữu toàn bộ transaction và gọi `CreditPolicy` qua contract do Mảng 1 sở hữu.

    Sinh viên → S-04 → RegisterPageModel: sectionId, termId, idempotencyKey, CSRF
    RegisterPageModel → RegistrationService.Register(actor,term,section,key)
    RegistrationService → IdempotencyStore: tra/claim key trong transaction
    IdempotencyStore → RegistrationService: receipt đã có? trả nguyên outcome/version; nếu chưa thì tiếp tục
    RegistrationService → Identity port: khóa SV và đọc trạng thái/scope
    RegistrationService → Periods port: khóa kỳ/đợt và kiểm nhóm/thời gian
    RegistrationService → Catalog port: lấy course/scope/prerequisite/schedule facts
    RegistrationService → SectionControl: khóa lớp, kiểm trạng thái nhận đăng ký
    RegistrationService → RegistrationPolicy: kiểm scope, tiên quyết, lịch, cùng môn
    RegistrationService → CapacityGuard: COUNT enrollment hiện hành khi đã giữ khóa lớp
    RegistrationService → CreditSnapshotReader: tổng tín chỉ từ Enrollment hiện hành cùng học kỳ
    RegistrationService → CreditPolicy contract: Evaluate(currentActiveCredits, requestedSectionCredits)
    CreditPolicy → RegistrationService: decision + projectedActiveCredits + reason
    RegistrationService → PostgreSQL: insert Enrollment + tăng RegistrationSet.Version + lưu receipt
    PostgreSQL → RegistrationService: commit
    RegistrationService → PageModel → Sinh viên: thành công + tổng tín chỉ hiện hành mới + QR version mới nhất

- Lỗi cú pháp/CSRF/auth trước service: không chạy mutation; browser hiển thị lỗi form hoặc yêu cầu đăng nhập lại. Người dùng sửa form rồi gửi ý định mới.
- Key trùng request có fingerprint khác: từ chối KeyConflict; không thay dữ liệu; người dùng reload để tạo key mới cho ý định khác.
- Tài khoản khóa, đợt/kỳ đóng, nhóm/scope sai, thiếu prerequisite, trùng lịch/cùng môn, vượt 20 tín chỉ, lớp khóa hoặc hết chỗ: transaction rollback, không insert enrollment, không tăng version, receipt lưu outcome nếu giao dịch được xử lý; UI báo đúng nguyên nhân và tổng hiện hành không đổi. Lớp đầy bị từ chối, không có hàng chờ.
- Catalog/Identity/Periods port hoặc PostgreSQL lỗi trước commit: rollback toàn transaction; không có ghi danh/chỗ/version nửa vời; UI giữ key và cho thử lại cùng thao tác sau khi dịch vụ ổn định.
- Deadlock/serialization failure: retry giới hạn phía server với cùng idempotency key; sau hết retry UI báo chưa xác định/không hoàn tất cùng correlation id. Người dùng thử lại cùng key; log kỹ thuật không chứa PII/payload.
- Commit thành công nhưng HTTP response mất: receipt đã commit. Browser retry cùng key nhận lại kết quả cũ và QR version/token có thể tái tạo ổn định; không tạo lượt ghi danh thứ hai. Nếu response mất trước khi biết commit, UI không tự đổi key.
- Sinh viên không thể xem bảng class occupancy như kết quả chính thức; một request khác có thể giành chỗ trước. Kết quả sau commit là nguồn chuẩn.

### 7.3 Hủy và đổi lớp

Hủy là mutation độc lập; lớp bị Admin khóa vẫn hủy được khi đợt/kỳ cho phép. Hủy thành công xóa enrollment hiện hành nên read model tổng tín chỉ giảm theo lớp vừa hủy. Đổi lớp giữ hai thao tác riêng theo REQ-CHANGE-01.

    Sinh viên → S-05: chọn Hủy lớp A, xác nhận
    PageModel → RegistrationService.Cancel(actor,term,enrollmentId,key)
    RegistrationService: tra idempotency → khóa SV → kiểm tài khoản/kỳ/đợt → khóa enrollment/set
    RegistrationService: delete Enrollment A + tăng version + lưu receipt trong transaction
    PostgreSQL: commit → trả thành công, chỗ A được giải phóng, tổng tín chỉ giảm, QR cũ invalid
    Sinh viên → S-03/S-04: gửi Register lớp B bằng key mới
    RegistrationService: chạy đầy đủ flow đăng ký; success hoặc business rejection

- Nếu hủy bị từ chối (kỳ/đợt đóng, tài khoản khóa, enrollment không thuộc SV), enrollment/version không đổi; UI báo lý do và cho thử lại chỉ sau khi có điều kiện phù hợp.
- Nếu lỗi giữa transaction, rollback delete/version/receipt; UI không nói đã hủy. Retry cùng key nếu chưa rõ kết quả.
- Nếu hủy A commit rồi đăng ký B thất bại vì hết chỗ/lịch/đợt, A vẫn đã hủy và B không tồn tại. UI giữ trạng thái này rõ, không rollback A.
- Retry sau commit trả receipt; no-op hoặc lỗi không đổi danh sách không tăng version và không làm QR hiện hành hết hiệu lực.

### 7.4 Quản lý đợt, lớp, tài khoản và đóng học kỳ

    Admin → PageModel → Use case tương ứng + ActorContext + CSRF
    Use case → server authorization/scope check
    Use case → PostgreSQL transaction: khóa hàng đích → đổi trạng thái → ghi AuditEvent cùng transaction
    Nếu success: commit → UI thông báo thay đổi và audit có correlation id
    Nếu failure: rollback → ghi audit thất bại trong transaction riêng → UI thông báo lỗi
    Nếu audit success-write lỗi: mutation rollback; structured log/correlation id và báo lỗi vận hành

- Tạo/đóng đợt kiểm quyền nhóm và giờ; lớp/account lock chỉ thay state do module sở hữu; enrollment cũ không bị xóa.
- Đóng học kỳ: MOD-003 giữ khóa term → kiểm kỳ trước/role → gọi MOD-004 snapshotter và đổi state trong cùng transaction. Snapshot failure khiến rollback cả trạng thái kỳ. Admin có thể thử lại sau khi xử lý lỗi.
- Admin Khoa bị từ chối khi đổi object ngoài Khoa; response không chứa dữ liệu đối tượng ngoài scope. Audit ghi actor/action/target/outcome theo ADR-09.

### 7.5 Nạp gói L2

    Operator/command → L2BundleReader → BundleValidator → staging batch
    Nếu validation errors: trả report theo nhóm/dòng; batch rejected; bộ dữ liệu active không đổi
    Nếu sạch: CatalogActivator kiểm version/frozen term → activate whole batch trong transaction
    Transaction lỗi: rollback toàn bộ activation; operator chạy lại cùng version sau khi xử lý
    Batch trùng version/checksum: idempotent outcome; không nhân đôi dữ liệu

- Admin xem trạng thái dữ liệu/readiness và lý do không thể mở đợt, nhưng không upload/sửa từng trường L2 trong màn hình Admin theo ADR-06; cơ chế/format cụ thể thuộc Developer Specification.
- Import version mới không sửa dữ liệu học kỳ đang chạy; chỉ dùng cho kỳ/lần vận hành sau.

### 7.6 Xuất và xác minh QR

    Sinh viên (đăng nhập) → ExportCertificate(actor,term)
    Documents → Registration current list + Identity profile + Catalog schedule
    Nếu list rỗng: NoCurrentEnrollment; không render PDF/QR mới
    Nếu có lớp: dùng handle + version hiện tại + exp (tính từ ngày UTC của issuedAt + TTL mặc định 30 ngày, cắt tối đa tại thời điểm đóng học kỳ), ký handle.version.exp.keyId.mac
    Documents → PDF bytes: tên/MSSV/kỳ/lớp/lịch/tín chỉ/tổng tín chỉ/giờ xuất/giờ hết hạn/QR
    Người ngoài (không session) → GET /xac-minh/{token} hoặc GET /api/verify/{token}
    QrVerificationService: parse token → kiểm HMAC constant-time → kiểm nowUtc < exp → kiểm handle/version hiện tại
    Nếu hợp lệ: build allowlist current data + lookup time → no-store response
    Nếu sai/hết hạn/cũ/không có handle: generic invalid response, không gọi PII projection

- PDF render failure không thay đổi enrollment/version/token; Sinh viên thử xuất lại. Mutation đăng ký/hủy trong lúc export được phân xử bằng consistent read; phiếu mang timestamp và list của cùng version.
- Nếu QR key/config không đọc được, public verification fail closed và log lỗi vận hành đã redact; không trả payload một phần. Operator khôi phục secret/key config; người dùng thử lại sau.
- QR stale sau add/cancel thành công hoặc quá `exp` (mặc định 30 ngày, cắt tại thời điểm đóng học kỳ) chỉ hiện thông báo chung; Sinh viên phải xuất phiếu mới. Failed/no-op/retry trong cùng ngày không làm đổi version hoặc token.
- Verify endpoint rate-limit, HTTPS, Cache-Control no-store, referrer policy hạn chế; raw URL/token không ghi structured log.

## 8. Validation, lỗi, log, naming và cấu trúc thư mục

### 8.1 Validation

- PageModel kiểm tra cú pháp, required field, độ dài, kiểu ngày giờ và antiforgery; mọi POST đổi trạng thái, gồm login, refresh, logout, đăng ký/hủy và Admin mutation, đều phải có antiforgery hợp lệ. Validation nghiệp vụ luôn chạy ở service trong transaction. Ẩn/disable nút chỉ là trợ giúp UI, không thay server authorization.
- Lỗi dữ liệu L2 được nhóm theo kỳ, entity, mã dòng/mã đối tượng và mã lỗi; report không được activate partial. Không ghi payload đầy đủ vào log nếu chứa thông tin định danh.
- Lỗi nghiệp vụ có mã ổn định, HTTP/page result phù hợp, câu tiếng Việt ngắn và hành động tiếp theo. Không dùng exception để điều khiển luồng thông thường; exception hệ thống được map thành lỗi chung + correlation id.
- Lỗi đăng nhập/refresh dùng response chung; invalid/replay/expired refresh không làm lộ session và yêu cầu đăng nhập lại. Access denied không tiết lộ object ngoài scope. QR invalid/stale/unknown luôn trả cùng thân trang, không có name/id/class.
- Lịch/giờ: lưu UTC có offset, hiển thị Asia/Ho_Chi_Minh; kiểm khoảng nửa mở [start,end). Tiền: decimal, VND, làm tròn đồng theo giả định NFR-11. String MSSV/mã lớp chuẩn hóa khoảng trắng/case theo quy tắc import.
- Request key tạo cho mỗi ý định add/cancel, có thể lưu trong form HTML và state phía browser; cùng ý định retry giữ key, ý định mới dùng key khác. Antiforgery token riêng vẫn bắt buộc cho login, refresh, logout và mutation khác.

### 8.2 Logging, audit và vận hành

- Mỗi request có correlation id; structured log ghi event code, severity, thời gian UTC, service/module, correlation id và outcome. Không ghi password, hash, cookie, HMAC secret, raw QR token, full request body hoặc lịch học/PII không cần thiết.
- Audit Admin ghi actor, action, target type/id, outcome, timestamp UTC, correlation id trong 90 ngày. Structured log lỗi hệ thống cũng được giữ 90 ngày tại log destination do runbook cấu hình. Audit thành công cùng transaction mutation; failure được ghi sau rollback bằng transaction riêng. Không có màn hình Admin để xem roster/audit do BA không cấp quyền này; nhóm vận hành tra bằng kênh được kiểm soát.
- Không ghi audit enrollment add/cancel của Sinh viên; Enrollment hiện hành và snapshot cuối kỳ là dữ liệu nghiệp vụ. Idempotency receipt chỉ giữ dữ kiện tối thiểu trong thời gian retry giả định Q-04.
- Retention log dùng lệnh bảo trì có kiểm soát theo ADR-04/09; không thêm worker. Lỗi purge/backup/restore tạo cảnh báo vận hành, không làm đổi enrollment.
- Secrets: session/data protection, Argon2id settings cần thiết và HMAC QR keys ở secret store/environment, không commit/bake image. Key ID hỗ trợ rotation; thao tác rotation phải giữ key cũ cần thiết để verify QR còn hiệu lực theo ADR-12.

### 8.3 Quy ước đặt tên và cấu trúc thư mục

- C# type/enum/property PascalCase; method/parameter camelCase; interface bắt đầu I; async method kết thúc Async. Public contract dùng tên nghiệp vụ (Register, Cancel, CloseTerm), không đặt theo UI control/DB.
- PostgreSQL schema/table/column snake_case, singular table names, PK/FK rõ; index đặt IX_<table>_<columns>, unique constraint UQ_<table>_<columns>, check CK_<table>_<rule>. Migration có tên động từ + đối tượng, reviewed cùng module sở hữu bảng.
- Mã lỗi là PascalCase/enum ổn định trong contract; UI copy tiếng Việt nằm trong Web presentation resource, không dùng message SQL/exception làm nội dung trực tiếp.
- Cấu trúc đề xuất, vẫn là một deploy/process theo ADR-01:

    CourseReg.sln
    src/
      CourseReg.Web/
        Api/
          AuthController.cs
          SectionsController.cs
          RegistrationsController.cs
          DocumentsController.cs
          AdminPeriodsController.cs
          AdminSectionsController.cs
          AdminStudentsController.cs
        Pages/Identity/
        Pages/Student/
        Pages/Admin/
        Pages/Verify/
        Pages/Shared/Registration/_CurrentCreditSummary.cshtml
        Presentation/
        Security/
        wwwroot/css/
      CourseReg.Contracts/
        Identity/
        Catalog/
        Periods/
        Registration/
        CreditPolicy/
        Fees/
        Documents/
        Audit/
        Common/
      Modules/
        Identity/{Application,Domain,Infrastructure,Migrations}
        Catalog/{Application,Domain,Infrastructure,Migrations}
        Periods/{Application,Domain,Infrastructure,Migrations}
        Registration/{Application,Domain,Infrastructure,Migrations}
        CreditPolicy/{Application,Domain}
        Fees/{Application,Domain,Infrastructure}
        Documents/{Application,Infrastructure}
        Audit/{Application,Infrastructure,Migrations}
    tests/
      CourseReg.UnitTests/
      CourseReg.IntegrationTests/
      CourseReg.BrowserTests/
    ops/
      compose/
      runbooks/
      security-evidence/
      backup-restore/

- Project reference một chiều từ Web/composition root tới contracts/modules. Module chỉ thấy contract cần dùng; không project-reference entity/Infrastructure nội bộ module khác. Shared transaction port/clock/ActorContext nằm trong Contracts/Common; `ICreditPolicy` thuộc riêng Contracts/CreditPolicy và không kéo Registration/DB vào contract.
- CI do Mảng 1 sở hữu chạy restore/build/analyzer, test command (`xUnit + Moq + WebApplicationFactory` và thu thập coverage bằng `Coverlet` với mục tiêu **≥ 50%**, upload báo cáo coverage artifact và hiển thị badge trạng thái ở `README.md`) và dependency check; test files/evidence do Mảng 4 sở hữu. Pipeline chạy PostgreSQL integration/browser acceptance và migration validation khi các suite sẵn sàng; Docker/Compose do Mảng 3 sở hữu. Không dùng SQLite để thay race/integration.

## 9. Kế hoạch test và kiểm chứng

Các TEST-xx dưới đây là thiết kế test case cho Dev/QA, chưa phải kết quả chạy. Unit test dùng **xUnit + Moq** (kiểm tra hành vi thực sự), API integration test dùng **`WebApplicationFactory`**, đo độ bao phủ mã nguồn bằng **Coverlet (mục tiêu ≥ 50%)**; mỗi case chỉ pass khi quan sát được cả trạng thái dữ liệu và phản hồi UI/API; test database concurrency dùng PostgreSQL thật theo ADR-11.

| ID / loại | Dữ liệu mẫu | Kết quả mong đợi; tiêu chí bao phủ |
|---|---|---|
| TEST-01 Integration + browser: readiness/import preflight | Kỳ T1 lần lượt thiếu dataset, thiếu scope, thiếu FeeRate; sau đó bundle hợp lệ. | Thiếu dữ liệu chặn mở đợt và report nhóm lỗi; bundle đủ cho tạo/mở đợt; Admin không sửa giá. Bao phủ AC-DATA-01,02,06,11,12. |
| TEST-02 Integration: nhóm Sinh viên | SV A có Faculty/Major/Cohort hợp lệ; SV B thiếu lần lượt một thuộc tính. | A match đúng một Major+Cohort; B không được cấp quyền dựa trên group không xác định. Bao phủ AC-DATA-03,04. |
| TEST-03 Integration: dữ liệu môn/lớp/điểm Đạt | Bundle có scope Faculty, lớp nhiều buổi, prerequisite X/Z; bản ghi Đạt kỳ trước, bản ghi cùng kỳ và thiếu scope. | Scope/lịch/prerequisite được nạp đúng; tất cả buổi được dùng; dữ liệu L2 không có form sửa; thiếu scope hoặc prerequisite mapping bị reject. Bao phủ AC-DATA-05,07,08,09,10. |
| TEST-04 Integration: L2 freeze | Kỳ đang chạy active v1; stage v2 đổi giờ/sức chứa/giá/scope; kỳ tương lai chưa chạy. | Kỳ chạy vẫn đọc v1; activate bị từ chối/hoãn theo policy freeze; gói hợp lệ của kỳ sau có thể activate. Bao phủ AC-DATA-13. |
| TEST-05 Unit + integration: đợt và boundary | K24/Major A có đợt; K25/Major A không có; hai đợt cùng kỳ; thời điểm StartAt và EndAt; đóng sớm rồi tạo đợt sau. | Chỉ nhóm đúng được thao tác; cùng học kỳ giữ định danh; StartAt nhận, EndAt từ chối; đóng sớm chặn đăng ký lẫn hủy, đợt mới hợp lệ mở lại nhóm. Bao phủ AC-PERIOD-01..06. |
| TEST-06 Integration: vòng học kỳ | T1 đang mở, T2 kế tiếp; ghi danh trước/sau đóng. | Kỳ đóng từ chối add/cancel nhưng cho đọc; không mở T2 khi T1 chưa đóng; history gắn niên khóa + HK code. Bao phủ AC-TERM-01..03. |
| TEST-07 Unit + integration: scope môn | SV có campaign phù hợp; offering scope toàn trường, Faculty F, Major B; SV thuộc Major A. | Toàn trường/Faculty F cho phép đúng các nhóm; Major B từ chối A trừ khi scope hợp khác bao gồm A. Bao phủ AC-ELIG-01..03. |
| TEST-08 Unit + integration: prerequisite | Y cần X và Z; ba fixture: chỉ Đạt X trước kỳ, Đạt X/Z ở kỳ trước, chỉ có enrollment X cùng kỳ. | Chỉ đủ cả X/Z đã Đạt trước kỳ mới pass. Bao phủ AC-PREREQ-01..03. |
| TEST-09 Integration + browser: đăng ký hợp lệ/không hợp lệ | SV mở, kỳ/đợt phù hợp, class còn chỗ; sau đó lần lượt sai từng điều kiện. | Success tạo đúng một enrollment; mỗi rejection không tạo partial row và UI hiện đúng tiếng Việt. Bao phủ AC-REG-01,02. |
| TEST-10 Unit + integration: lịch | Hai buổi cùng thứ giao nhau; khác thứ; chạm biên; hai lớp ứng viên trùng với nhau nhưng chưa chọn. | Giao giờ bị từ chối; khác thứ/chạm biên không bị coi trùng; danh sách không ẩn các lớp chỉ vì lịch ứng viên của chúng trùng. Bao phủ AC-SCH-01..03. |
| TEST-11 Integration: một môn một lớp | SV có class A của course M; thử class B cùng M; hủy A rồi đăng ký B trong đợt sau. | B bị từ chối khi A hiện hành; sau hủy có thể đăng ký B nếu điều kiện khác đạt. Bao phủ AC-REG-03,04. |
| TEST-12 Race integration PostgreSQL | Section capacity=1; 50 SV khác nhau gửi đồng thời; lặp 100 vòng. | Chính xác một success mỗi vòng, count ≤1, không oversell; p95 ghi nằm trong mục tiêu dưới workload. Bao phủ AC-CAP-01,02, SCN-01. |
| TEST-13 Integration + browser: hủy | SV có enrollment lớp đang bị khóa; đợt mở; sau đó đợt đóng/kỳ đóng. | Hủy lớp locked vẫn thành công, giải phóng đúng một chỗ; khi đợt/kỳ đóng, enrollment không đổi. Bao phủ AC-CAN-01,02. |
| TEST-14 Browser acceptance: đổi lớp | SV giữ A, hủy A thành công, B hết chỗ hoặc trùng điều kiện. | A vẫn hủy, B không có; UI không tuyên bố đổi lớp hoàn tất/không tự khôi phục A. Bao phủ AC-CHANGE-01. |
| TEST-15 Fault-injection integration PostgreSQL | Dừng process/throw sau insert trước commit; lần khác commit xong nhưng ngắt response; retry cùng key. | Lỗi trước commit rollback toàn bộ; retry sau commit lấy cùng receipt, đúng một enrollment/chỗ/version. Bao phủ AC-FAIL-01,02 và NFR-05. |
| TEST-16 Browser + authorization integration: Admin đợt | Admin Khoa F chọn nhóm trong F và nhóm ngoài F; Admin cấp cao chọn nhiều khoa. | F được thao tác trong scope; ngoài scope bị 403/denied; nhiều nhóm được chọn rõ có cùng thời gian; audit có kết quả. Bao phủ AC-ADMIN-01,02. |
| TEST-17 Browser + integration: quản lớp | Lớp có capacity/enrollment; Admin lock/unlock; thử lớp môn dùng nhiều khoa bằng Admin Khoa. | Hiện đúng capacity/active/remaining; khóa giữ enrollment và dữ liệu L2; từ chối new add; reopen nhận add khi rules cho phép; scope được áp ở server. Bao phủ AC-ADMIN-03..05. |
| TEST-18 Browser + authorization integration: tài khoản | Admin Khoa F search SV trong/ngoài F; khóa SV có enrollment rồi đăng nhập/cancel; Admin cấp cao unlock. | Kết quả search chỉ MSSV/tên/trạng thái trong scope; khóa chặn login và student actions nhưng giữ enrollment; không hiện history/roster. Bao phủ AC-ADMIN-06,07. |
| TEST-19 Integration + browser: history | A add rồi cancel, B còn khi đóng; một term khác không còn enrollment; kỳ sau tiếp tục mở/đóng; thử request history của SV khác. | Snapshot chỉ B; kỳ rỗng không có mục; kỳ cũ không mất theo 90-day log purge; truy cập người khác bị deny. Bao phủ AC-HIST-01..04. |
| TEST-20 Integration + browser: lịch PDF và preview | SV có A/B hiện hành, C chưa đăng ký, D đã hủy; xem lịch C rồi export. | Lịch preview C không reserve seat; PDF chứa A/B và mọi buổi tương ứng, không C/D/fee. Bao phủ AC-SCHED-01..03. |
| TEST-21 Unit + browser: phí | 3 tín chỉ, 500.000 VND, cohort year 1 và 2; nhiều môn; thiếu rate. | Quote lần lượt 1.650.000 và 1.800.000 theo rounding; mỗi môn hiển thị riêng, không có tổng kỳ; thiếu rate chặn mở đợt. Bao phủ AC-FEE-01..05. |
| TEST-22 Integration: audit/retention | Admin đổi period/section/account thành công và lỗi; audit và system-error log quá 90 ngày; enrollment snapshot có cùng thời điểm. | Audit success cùng mutation, failure có actor/action/target/outcome sau rollback; purge audit/system-error log cũ không xóa snapshot; log không chứa payload/token. Bao phủ AC-AUDIT-01,02; NFR-07,09. |
| TEST-23 Browser + integration: PDF/QR mới | SV có 1+ current enrollment, export; sau đó cancel lớp cuối, thử export. | PDF đủ name/MSSV/term/classes/schedule/credits per class/total/export time/expiry time/QR; không fee; sau hủy lớp cuối không export được. Bao phủ AC-QR-01,06. |
| TEST-24 Browser/security integration: verify | Token đúng còn hạn, token đúng nhưng quá `exp` (hoặc sau đóng học kỳ), token cũ sau add/cancel, token random, token bị sửa `exp`, token với MSSV/ID thay vì token; caller anonymous. | Token đúng còn hạn hiển thị current allowlist + lookup time; expired/tampered/stale/fake/unknown đều cùng nội dung không PII; MSSV không tra được. Bao phủ AC-QR-02..05,08. |
| TEST-25 Integration: QR retry/no-op/mobile | Export token v1; fail add, no-op/retry request; success add; mở cũ/mới trên mobile. | Fail/no-op/retry giữ QR hiện hành; success mutation rotate version; old generic invalid, new valid; trang valid không yêu cầu login. Bao phủ AC-QR-03,07; SCN-13..17. |
| TEST-26 Browser acceptance: luồng SV/trạng thái | Synthetic SV thao tác xem/list/detail/register/cancel/current/history/fee/export; fixture success, empty, validation failure, timeout. | Tất cả chức năng ROLE-01 dùng được; loading/success/error/empty khác biệt, tiếng Việt, rejection không thành success. Bao phủ AC-UI-01,04. |
| TEST-27 Browser + authorization acceptance: UI Admin | Admin Khoa/Admin cấp cao thử mọi nav/action; thử URL/object ngoài scope; assert không có roster/history/CRUD L2. | Chỉ nav/action hợp quyền; higher admin có close-term; server deny bypass; lớp/account/campaign views đúng. Bao phủ AC-UI-02,06. |
| TEST-28 Browser responsive/accessibility smoke | S-03/04/05/06/08, A-02/03/04/05, V-01 ở 360, 768, 1280 CSS px; bàn phím/focus, text dài và quét từ điện thoại trong mạng lab không cần Internet. | Nút/thông tin thiết yếu không bị cắt/che; không cần desktop; public QR không login và không có lookup input. Bao phủ AC-UI-03,05; NFR-12. |
| TEST-29 Performance acceptance | 1.000 account, 200 section, 50 SV gần đồng thời; profile browse/schedule/register/cancel. | p95 list/schedule ≤3s, register/cancel ≤5s; báo cáo runtime/PG/workload; không vượt capacity. Bao phủ NFR-01..04. |
| TEST-30 Security test: Argon2id | Seed synthetic account, kiểm hash stored PHC (`m=65536 KiB, t=3, p=2`), login đúng/sai, nâng parameter, burst login. | Salt riêng, tham số đúng `65536/3/2`, không plaintext, đúng password verify, wrong password deny, rehash khi cần; không OOM/rate limit đúng. Bao phủ NFR-16, ADR-16. |
| TEST-31 Security acceptance: ASVS/TLS/CORS/API | Evidence matrix ASVS 5.0 L2 và Top 10:2025; HTTPS/HTTP, allowed/disallowed origins, cookies, CSRF, headers, Swagger UI, `ProblemDetails`, `401` vs `403`, dependency scan. | HTTPS enforced, HSTS/Secure cookie đúng, exact allowlist và CSRF cho cookie-auth pass; Swagger/API trả đúng HTTP verb/status code và `ProblemDetails`; không còn finding Critical/High chưa xử lý; lưu evidence. Bao phủ NFR-17. |
| TEST-32 Container + synthetic-data check | Build bàn giao từ multi-stage Docker image/Compose; gõ `docker compose up` trên DB trống; inspect seed và source. | App chạy container, PostgreSQL có healthcheck và volume bền khi restart, migration + seed (≥3 nhóm/Khoa, ≥5 môn/lớp, ≥10 SV) tự chạy không cần thao tác tay, mã app là C#, dataset chỉ synthetic, secret ngoài image. Bao phủ NFR-10,14,15,19. |
| TEST-33 Restore rehearsal | Hai lần từ lab host sạch, backup mã hóa ngoài host, image/config/secrets theo runbook. | Full stack đăng nhập được trong ≤30 phút, mất ≤24h data; lưu restore point, thời gian, image/tag và kết quả. Bao phủ NFR-06,18,19 và SPIKE-02. |
| TEST-34 Auth lifecycle acceptance: browser + API + security integration | Tài khoản synthetic Student/Admin, signing key `kid`, session family; thử access expiry 15 phút, refresh token idle 7 ngày và absolute 30 ngày, refresh rotation/replay, logout, account lock, password change, role/scope change, hai tab refresh đồng thời; thử gọi `/api/**` bằng cả `Authorization: Bearer` (trên Swagger/`WebApplicationFactory`) lẫn cookie, kiểm `401` vs `403`. Gửi POST login/refresh/logout/register/Admin xác thực cookie thiếu/sai antiforgery; kiểm access/refresh cookies và QR public. | JWT signature/issuer/audience/expiry/session được xác minh; login hợp lệ phát access JWT + refresh token; Bearer và cookie đều phân biệt đúng `401`/`403`; access hết hạn refresh hợp lệ; mỗi refresh tiêu thụ token cũ và gia hạn idle nhưng không vượt absolute; hai tab dùng single-flight; idle/absolute expiry hoặc revoked từ chối; replay thu hồi cả family; logout revoke family; lock/password change revoke mọi phiên; role/scope mới có hiệu lực ngay; cookie `HttpOnly`, `Secure`, `SameSite=Strict`, refresh cookie chỉ gửi tới handler; POST cookie thiếu antiforgery bị từ chối; không lưu token phía client storage; QR public không yêu cầu đăng nhập. Bao phủ NFR-20, ADR-05 và auth-related NFR-08. |
| TEST-35 Credit policy + transaction + UI acceptance | Unit inputs 18+2, 19+2; PostgreSQL fixture có enrollment hiện hành cùng kỳ và lớp 1/2 tín chỉ; hai request song song cùng Student; Sinh viên fixture có nhiều mức học lực; browser S-03/S-05. | 18+2 được chấp nhận, projected/current total là 20; 19+2 bị từ chối, tổng vẫn 19 và UI nêu vượt mức 20; hủy hợp lệ làm tổng giảm và cho đăng ký lớp khác nếu tổng mới ≤20; race tổng 19 với lớp 1 và 2 không thể cho cả hai thành công, tổng cuối ≤20; mức học lực không làm đổi quyết định; S-03 và S-05 hiển thị tổng hiện hành, không có nhãn/số tín chỉ còn lại. Bao phủ AC-CREDIT-01..05 và SCN-18. |

### 9.1 Gắn kịch bản BA với test

| Kịch bản | Test tối thiểu |
|---|---|
| SCN-01 Tranh chỗ cuối | TEST-12 |
| SCN-02 Mất response sau commit | TEST-15, TEST-25 |
| SCN-03 Khóa lớp trong đợt mở | TEST-13, TEST-17 |
| SCN-04 Hết đợt khi lớp khóa | TEST-05, TEST-13 |
| SCN-05 Scope Admin và môn dùng chung | TEST-07, TEST-16, TEST-17 |
| SCN-06 Môn ngoài Ngành | TEST-07 |
| SCN-07 Tiên quyết theo kỳ | TEST-08 |
| SCN-08 Cùng môn/nhiều lớp trùng lịch | TEST-10, TEST-11 |
| SCN-09 Lịch sử cuối kỳ | TEST-19 |
| SCN-10 Phí theo năm Khóa | TEST-21 |
| SCN-11 Dữ liệu thiếu trước khi mở | TEST-01 |
| SCN-12 Tài khoản khóa | TEST-18 |
| SCN-13 QR cũ sau đổi đăng ký | TEST-24, TEST-25 |
| SCN-14 QR giả/không tìm MSSV | TEST-24 |
| SCN-15 Frontend từ chối đăng ký | TEST-09, TEST-26 |
| SCN-16 QR mobile | TEST-28 |
| SCN-17 Thao tác no-op không revoke QR | TEST-25 |
| SCN-18 Hạn mức tín chỉ chung và race cùng Sinh viên | TEST-35 |



## 10. Bảng chi phí thay đổi

Ước lượng số file là số file C#/Razor/migration/test/evidence mới hoặc sửa khi FUT được yêu cầu; không tính generated build output. Một thay đổi không quá 3 module. Các con số là dự báo, Dev cập nhật khi nhận CR cụ thể.

| Thay đổi dự báo | File ước tính | Module bị sửa | Kiểm soát giới hạn |
|---|---:|---|---|
| FUT-01 [Giả định] L2 sync/transport mới | 5 | 2: MOD-002 Catalog + Web/ops adapter composition | Bundle DTO/atomic activator không đổi; format adapter cô lập. |
| FUT-02 [Giả định] Giá/hệ số/công thức mới | 5 | 2: MOD-005 Fees + MOD-002 Catalog nếu thêm input/version | FeeFormulaVersion/Strategy, quote có version; không sửa các module UI/Registration nếu contract giữ nguyên. |
| FUT-03a [Giả định] Payment/debt gate | 7 | 3: Payments mới + MOD-005 Fees + MOD-004 Registration | Payments sở hữu trạng thái giao dịch; Fees không biến thành ledger; Registration gọi eligibility port. |
| FUT-03b [Giả định] Đổi mức trần chung 20 tín chỉ | 3 | 2: MOD-008 CreditPolicy + MOD-004 Registration nếu contract/input đổi | Giữ policy thuần và transaction snapshot; đổi semantics phải có baseline/CR nghiệp vụ mới. |
| FUT-03c [Giả định] Hạn mức theo nhóm/ngoại lệ học vụ cá nhân | 6 | 3: EligibilityExceptions mới + MOD-008 CreditPolicy + MOD-004 Registration | Fact/authorization rõ, có actor/reason/scope; không cấp ngoại lệ bằng claim client hoặc bỏ qua luật hiện hành. |
| FUT-04a [Giả định] QR hết hạn theo thời gian | 4 | 1: MOD-006 Documents/QR | Thêm validity policy/config/test; giữ generic invalid response. |
| FUT-04b [Giả định] QR giới hạn người nhận/đòi đăng nhập | 7 | 2: MOD-006 Documents/QR + MOD-001 Identity | Chỉ thêm identity handshake nếu BA đổi public-reader semantics; QR baseline vẫn public. |
| FUT-05 [Giả định] Nhiều nguồn identity | 5 | 1: MOD-001 Identity + adapter/config Web | Provider adapter ánh xạ thành ActorContext; module nghiệp vụ giữ contract. |

- Không dòng nào vượt ngưỡng 3 module. FUT-03 chỉ dự báo payment và thay đổi chính sách tín chỉ; baseline hiện hành không có danh sách chờ. Nếu nhiều thay đổi FUT-03 được yêu cầu cùng lúc, rà lại boundary trước khi Dev nhận việc.
- Nếu ước lượng thực tế sau CR vượt 3 module, không chấp nhận bằng cách rải thay đổi qua boundary; quay lại sửa module contract, data ownership hoặc chia dọc thay đổi trước bàn giao.

## 11. Tự chấm SOLID, coupling/cohesion và khả năng test

| Tiêu chí | Đánh giá | Chỗ cần lưu ý / quyết định |
|---|---|---|
| SRP | Tốt: UI binding/API controller, rich domain entities, luật đăng ký (`IRegistrationRule`), nguồn L2, phí, QR và audit có chủ sở hữu riêng. | `RegistrationService` điều phối giao dịch và gọi tập luật nhưng không chứa renderer/hash/import; giữ use case orchestration mỏng. |
| OCP | Đạt tốt: tập luật `IRegistrationRule` (Strategy/Specification), `IFeeFormulaStrategy`, `IL2BundleSource` (Adapter) và `Argon2idPasswordHasherAdapter` cho phép mở rộng không sửa luồng lõi. | Không dựng extension framework dư thừa ngoài phạm vi. Sửa luật nghiệp vụ vẫn phải review REQ/CR và thêm test. |
| LSP | Đạt qua interface/strategy: mọi `IRegistrationRule`, `IFeeFormulaStrategy`, `ICreditPolicy` và repository port đều tuân thủ cùng hợp đồng result/error và semantics giao dịch. | Không tạo subtype để lách quyền hoặc đổi ngữ nghĩa lỗi ngoài hợp đồng. |
| ISP | Public ports hẹp theo capability, DTO read-only cụ thể. | Tránh một `ICourseRegService` lớn; tách query, mutation, term-finalizer khi contract được cài. |
| DIP | PageModel/API Controller/use case phụ thuộc port; infra PostgreSQL/PDF/Argon2/HMAC được inject. | Composition root (`Program.cs`) nối module; không để domain gọi static provider/EF context. |
| Coupling | Thấp ở mã nguồn: module đi qua contract, không import entity/DbContext lẫn nhau. | Registration cần facts từ Identity/Periods/Catalog và dùng chung transaction; đây là coupling nghiệp vụ chủ ý để bảo đảm đúng đắn, cần PostgreSQL integration tests. |
| Cohesion | Cao: Catalog giữ L2 facts, Registration giữ enrollment + class registration state, Periods giữ kỳ/đợt, Fees chỉ tính, Documents chỉ xuất/xác minh, Audit chỉ log Admin/system. | Trường L2 và SectionRegistrationControl phải giữ tách chủ sở hữu để Admin đổi trạng thái không sửa bản gốc. |
| Testability | Cao: policy/calculation thuần có unit tests; lock/constraint/import/rollback dùng PostgreSQL; role/mobile/QR dùng browser acceptance; restore/security có rehearsal/evidence. | Mock không thay race test; không tuyên bố đạt NFR security/restore trước khi evidence thật có kết quả. |

- Chấp nhận một ràng buộc runtime: TermClosureCoordinator và Registration snapshot dùng chung transaction để không tạo kỳ đã đóng thiếu snapshot. Đây không phải dependency tới entity nội bộ; contract có transaction scope và được kiểm bằng integration test.
- Nếu module share DbContext, truy vấn bảng khác module hoặc gọi ngược Web/PageModel, coi là vi phạm boundary và sửa trước merge.

## 12. Danh sách task dọc cho Dev

Task được chia theo module và file sở hữu để các Mảng không cùng sửa một phần. Mảng 1 sở hữu project scaffold, CI, Identity cốt lõi và contract/implementation thuần của CreditPolicy. Mảng 2 sở hữu Catalog, dữ liệu/môn/lớp/tiên quyết, Periods và Audit. Mảng 3 sở hữu Docker và toàn bộ Registration transaction/read model. Mảng 4 sở hữu PDF/QR, test tổng thể, coverage và video demo. Mảng 1 chỉ sở hữu luồng đăng nhập/token; Mảng 4 chỉ sở hữu xác minh QR public, không sửa handler đăng nhập.

| Mảng | Task | Ranh giới file/module |
|---|---|---|
| Mảng 1 | TASK-01, TASK-02, TASK-07, TASK-11 | Khung solution/CI; `Modules/Identity/**`, `Pages/Identity/**`, `Pages/Admin/Students/**`; `CourseReg.Contracts/CreditPolicy/**`, `Modules/CreditPolicy/**`. |
| Mảng 2 | TASK-04, TASK-05, TASK-06, TASK-17 | `Modules/Catalog/**`, `Modules/Periods/**`, `Modules/Fees/**`, `Modules/Audit/**`, các trang Admin/catalog/section thuộc các module này. |
| Mảng 3 | TASK-03, TASK-08, TASK-09, TASK-10, TASK-12, TASK-16 | Docker/Compose; `ops/backup-restore/**`; `Modules/Registration/**`, `CourseReg.Contracts/Registration/**`, `Pages/Student/Registration/**`, `_CurrentCreditSummary` partial. |
| Mảng 4 | TASK-13, TASK-14, TASK-15, TASK-18 | `Modules/Documents/**`, `Pages/Student/Documents/**`, `Pages/Verify/**`, toàn bộ test/evidence/coverage và video demo. |

**Ranh giới REQ-CREDIT-01 :** Mảng 1 là chủ sở hữu duy nhất của `CreditPolicy` và contract `ICreditPolicy` trong `CourseReg.Contracts/CreditPolicy/**`; hàm quyết định thuần nhận `currentActiveCredits` và `requestedSectionCredits`, trả accepted/projected total/reason theo mức 20. Mảng 3 chỉ sở hữu Enrollment, student lock, snapshot tổng từ enrollment hiện hành, transaction, lời gọi contract và read model/UI summary S-03/S-05. Mảng 3 không chép ngưỡng 20 hoặc sửa contract/policy; Mảng 1 không sửa Registration, truy vấn enrollment hay UI đăng ký. Thay đổi contract cần Architect điều phối và vẫn giữ một chủ sở hữu file.

### TASK-01 — Khung project và CI (Mảng 1)

- Slice: tạo solution/project C# cho modular monolith, shared common contracts và Razor shell; dựng CI restore/build/format-analyzer/dependency check, có bước chạy test suite khi Mảng 4 bổ sung. CI không build image/container.
- Phụ thuộc: không có.
- File sở hữu: solution/project scaffold, `CourseReg.Contracts/Common/**`, workflow CI. Không sở hữu Dockerfile, Compose hay test case.
- DoD: solution restore/build được; CI chạy nhất quán (kèm xuất/upload coverage artifact khi có `tests/`); `README.md` có badge trạng thái CI; test command được tích hợp; health/readiness không lộ PII; không có secret trong source. Docker thuộc TASK-03 riêng.

### TASK-02 — Xác thực cốt lõi JWT/refresh (Mảng 1)

- Slice: login/logout, refresh handler, access JWT, session/family store, refresh digest/rotation/replay detection, cookie/CSRF và current-role authorization theo ADR-05; không phụ trách trang QR public.
- Phụ thuộc: TASK-01, TASK-17 (AuditWriter contract).
- File sở hữu: `Modules/Identity/**`, `CourseReg.Contracts/Identity/**`, `Pages/Identity/**`, security/auth configuration. Không sửa `Pages/Verify/**` hoặc test suite của Mảng 4.
- DoD: access JWT 15 phút; refresh opaque ≥256 bit, idle 7 ngày/absolute 30 ngày, rotate mỗi lần; digest cũ nhận diện replay và revoke cả family; logout revoke family; lock/password change revoke mọi session; Argon2id đúng tham số `65536 KiB / 3 / 2`; Razor/browser giữ `HttpOnly/Secure/SameSite=Strict` + antiforgery; REST API `/api/auth/**` hỗ trợ thêm `Authorization: Bearer` cho Swagger UI và phân biệt rõ `401`/`403`; role/scope được đọc hiện hành phía server. Mảng 4 xác minh theo TEST-34.

### TASK-03 — Docker Container và Compose (Mảng 3)

- Slice: đóng gói web (Razor + REST API/Swagger) và PostgreSQL cho lab/demo, multi-stage Dockerfile, persistent volume, health dependencies, tự chạy EF migration và seed dữ liệu mẫu idempotent (≥3 Khoa/Ngành, ≥5 học phần/lớp, ≥10 Sinh viên) khi khởi động dev/demo, cấu hình qua environment/secret ngoài image.
- Phụ thuộc: TASK-01.
- File sở hữu: `Dockerfile`, `.dockerignore`, Compose và mẫu cấu hình môi trường trong `ops/compose/**`. Không sửa solution scaffold hoặc CI workflow của TASK-01.
- DoD: `docker compose up` tự dựng, migrate, seed và chạy app ngay không cần bước thủ công; restart web không mất DB; có healthcheck; secret không bake vào image; mạng lab dùng được cho xác minh QR. Mảng 4 kiểm tra gói bàn giao bằng TEST-32.

### TASK-04 — Dữ liệu L2, môn, lớp và tiên quyết (Mảng 2)

- Slice: stage/validate/activate bundle; catalog read model; organization, course, scope, offering, section, lịch, passed result và prerequisite links.
- Phụ thuộc: TASK-01, TASK-17.
- File sở hữu: `Modules/Catalog/**` và trang readiness/import/catalog thuộc Catalog. Không ghi Enrollment hoặc sửa dữ liệu L2 qua Admin.
- DoD: batch lỗi không activate partial; batch sạch activate atomic; version/checksum idempotent; freeze kỳ chạy; đủ fixtures cho scope, nhiều buổi và prerequisite. Test/evidence tích hợp nằm trong TASK-18.

### TASK-05 — Đợt và trạng thái học kỳ (Mảng 2)

- Slice: campaign, nhóm Major+Cohort, thời gian, đóng sớm, term lifecycle; gọi Registration finalizer contract khi đóng kỳ.
- Phụ thuộc: TASK-02, TASK-04, TASK-17.
- File sở hữu: `Modules/Periods/**`, `Pages/Admin/Periods/**`. Mảng 3 sở hữu implementation `FinalizeTerm` ở Registration; hai phần nối qua contract, không cùng sửa file.
- DoD: scope Admin/biên thời gian/readiness đúng; close-term và snapshot atomic qua public port; lỗi snapshot rollback close. Acceptance nằm trong TASK-18.

### TASK-06 — Tìm lớp và khoản phí (Mảng 2)

- Slice: S-03 danh sách/lọc lớp, chi tiết S-04 và fee quote từng môn; render current-credit summary component do Mảng 3 cung cấp mà không sở hữu logic/read model đó.
- Phụ thuộc: TASK-02, TASK-04, TASK-05, TASK-08.
- File sở hữu: `Modules/Fees/**` và phần catalog/fee của `Pages/Student/Sections/**`; không sửa `_CurrentCreditSummary` partial hoặc Registration contract.
- DoD: list/detail dùng catalog facts; lớp trùng lịch vẫn hiện; phí riêng từng môn; không có tổng học phí; S-03 đặt đúng summary slot và không hiển thị số tín chỉ còn lại. UI/integration acceptance thuộc TASK-18.

### TASK-07 — Hợp đồng và CreditPolicy thuần (Mảng 1)

- Slice: contract input/output và quyết định `currentActiveCredits + requestedSectionCredits <= 20`; không chứa repository, lock, enrollment, transaction, UI hay học lực.
- Phụ thuộc: TASK-01.
- File sở hữu duy nhất: `CourseReg.Contracts/CreditPolicy/**`, `Modules/CreditPolicy/**`. Mảng 3 chỉ consume contract; mọi thay đổi contract do Mảng 1 thực hiện sau điều phối của Architect.
- DoD: 20 được chấp nhận, >20 từ chối và projected total/reason rõ; policy không có I/O; không có ngưỡng riêng theo học lực. Mảng 4 xác minh policy/flow qua TEST-35.

### TASK-08 — Đăng ký nguyên tử và tổng tín chỉ (Mảng 3)

- Slice: register; khóa Student rồi Section; đọc snapshot enrollment/tín chỉ cùng kỳ; gọi CreditPolicy contract; ghi Enrollment/idempotency/version; cung cấp read model `currentActiveCredits` cho S-03/S-05.
- Phụ thuộc: TASK-02, TASK-04, TASK-05, TASK-07, TASK-17.
- File sở hữu: `Modules/Registration/**`, `CourseReg.Contracts/Registration/**`, `Pages/Student/Registration/**`, `_CurrentCreditSummary` partial. Không sửa `CourseReg.Contracts/CreditPolicy/**` hoặc `Modules/CreditPolicy/**`.
- DoD: mọi luật được kiểm trong transaction PostgreSQL; dùng số tín chỉ L2 của lớp và chỉ Enrollment hiện hành cùng term; không tin client/cache; UI hiện tổng hiện tại; credit-limit rejection không ghi Enrollment/version; race cùng SV không cộng dồn vượt 20. Acceptance nằm trong TEST-35.

### TASK-09 — Hủy và đổi lớp hai bước (Mảng 3)

- Slice: hủy hiện hành, cập nhật version/idempotency/read model; đổi lớp vẫn là hủy rồi đăng ký riêng.
- Phụ thuộc: TASK-08.
- File sở hữu: Registration cancel use case và `Pages/Student/Registration/**`; không sửa policy module.
- DoD: hủy hợp lệ giảm tổng tín chỉ; request khác chỉ được đăng ký nếu policy cho phép; lỗi/no-op không đổi enrollment/version; đăng ký lớp mới thất bại không khôi phục lớp cũ. Acceptance trong TEST-13/14/35.

### TASK-10 — Sức chứa và khóa/mở lớp Admin (Mảng 3)

- Slice: Admin xem capacity/active/remaining tổng hợp và khóa/mở SectionRegistrationControl.
- Phụ thuộc: TASK-02, TASK-04, TASK-08, TASK-17.
- File sở hữu: Registration class-control use case và `Pages/Admin/Sections/**`; Catalog section facts chỉ đọc qua port.
- DoD: Admin Khoa chỉ thao tác trong scope; không có roster; khóa giữ enrollment và chặn add; unlock cho phép đăng ký khi điều kiện đạt; mutation dùng audit port. Acceptance trong TEST-17.

### TASK-11 — Tra và khóa/mở tài khoản Sinh viên (Mảng 1)

- Slice: search MSSV theo scope và các trường được phép, lock/unlock account; Identity revoke session khi khóa.
- Phụ thuộc: TASK-02, TASK-17.
- File sở hữu: `Pages/Admin/Students/**` và Identity account query/lock. Không sở hữu lịch sử/Enrollment.
- DoD: chỉ hiển thị MSSV/tên/trạng thái; scope kiểm ở server; khóa từ chối login/action và giữ Enrollment/chỗ; audit qua port. Acceptance trong TEST-18/34.

### TASK-12 — Snapshot kỳ và lịch sử (Mảng 3)

- Slice: implement `FinalizeTerm` và student history read model theo snapshot cuối kỳ; Periods gọi contract để close trong cùng transaction.
- Phụ thuộc: TASK-05, TASK-08, TASK-09.
- File sở hữu: Registration snapshot/history storage/query và `Pages/Student/History/**`; không sửa Periods close coordinator.
- DoD: snapshot bất biến chỉ gồm lớp còn hiệu lực; term empty không có history item; lỗi giữa chừng rollback; chỉ Sinh viên sở hữu đọc được. Acceptance trong TEST-06/19.

### TASK-13 — PDF lịch cá nhân (Mảng 4)

- Slice: xem/export lịch hiện hành; layout list/mobile và PDF.
- Phụ thuộc: TASK-04, TASK-08, TASK-09.
- File sở hữu: `Modules/Documents/SchedulePdf/**`, `Pages/Student/Documents/Schedule/**`; chỉ đọc Registration/Catalog qua ports.
- DoD: preview không giữ chỗ; PDF có mọi buổi của lớp hiện hành, không lớp đã hủy/ứng viên/học phí; không thay đổi Enrollment. Acceptance trong TEST-20/28.

### TASK-14 — Phiếu đăng ký PDF và QR (Mảng 4)

- Slice: export certificate từ projection của Registration/Identity/Catalog; chứa QR version hiện hành.
- Phụ thuộc: TASK-08, TASK-09.
- File sở hữu: `Modules/Documents/RegistrationCertificate/**`, `Pages/Student/Documents/Certificate/**`; không sửa Registration transaction hoặc auth handlers.
- DoD: chỉ export khi còn lớp hiện hành; PDF có allowlist, credits/tổng tín chỉ, issuedAt và expiryAt, không học phí; token ký HMAC dạng `handle.version.exp.key_id.mac` (TTL mặc định 30 ngày, cắt tối đa tại thời điểm đóng học kỳ); retry cùng version/ngày cho cùng token; không log raw token. Acceptance trong TEST-23/25.

### TASK-15 — Xác minh QR công khai (Mảng 4)

- Slice: anonymous V-01 và `GET /api/verify/{token}` verify token, kiểm `exp` và `version` hiện hành, trang/response lỗi generic. Đây là xác minh QR, không phải đăng nhập cốt lõi của TASK-02.
- Phụ thuộc: TASK-14.
- File sở hữu: `Modules/Documents/QrVerification/**`, `Pages/Verify/**`; không gọi Identity session/auth middleware và không sửa `Pages/Identity/**`.
- DoD: không login/search-by-ID; expired/tampered/stale/fake/unknown có response chung không PII; allowlist hiện hành + lookup time; no-store/rate limit/HTTPS; responsive 360px và dùng được trong lab. Acceptance trong TEST-24/25/28.

### TASK-16 — Backup và restore rehearsal (Mảng 3)

- Slice: backup PostgreSQL mã hóa mỗi 12 giờ ra ngoài host, cảnh báo tuổi backup, giữ image/config/secret recovery và runbook khôi phục full stack.
- Phụ thuộc: TASK-03, TASK-08, TASK-17.
- File sở hữu: `ops/backup-restore/**`, container/runtime restore configuration thuộc Mảng 3; không sửa CI workflow hoặc feature module khác.
- DoD: hai rehearsal từ host lab sạch; full service ready trong ≤30 phút, mất không quá 24 giờ dữ liệu; lưu restore point, image/tag, config/secret recovery, thời gian và người thực hiện; không tuyên bố pass trước khi đo. Mảng 4 ghi evidence trong TEST-33.

### TASK-17 — Audit Admin và log vận hành (Mảng 2)

- Slice: audit append-only, failure path, structured error log/redaction, retention command và contract dùng chung.
- Phụ thuộc: TASK-01.
- File sở hữu: `CourseReg.Contracts/Audit/**`, `Modules/Audit/**`; các Mảng khác chỉ gọi contract.
- DoD: audit Admin success cùng transaction, failure sau rollback, actor/time/target/outcome/correlation; purge 90 ngày không xóa history; không raw password/token/QR hay audit thành công từng enrollment của SV. Acceptance trong TEST-22.

### TASK-18 — Kiểm thử tổng thể, coverage và video demo (Mảng 4)

- Slice: sở hữu test suite unit/integration/browser, map AC/SCN/NFR, kiểm PostgreSQL concurrency/auth/QR/security, coverage report và video demo end-to-end.
- Phụ thuộc: TASK-01..TASK-17.
- File/artifact sở hữu: `tests/**`, ma trận coverage/evidence và video demo; CI chạy chúng nhưng workflow do Mảng 1 sở hữu. Mảng 4 báo lỗi cho Mảng sở hữu feature để sửa file implementation.
- DoD: TEST-01..TEST-35 có kết quả và trace tới AC/NFR; dùng `xUnit + Moq`, `WebApplicationFactory` và đo coverage bằng `Coverlet` với ngưỡng **≥ 50%**; report coverage được lưu và upload từ CI, không bỏ test để làm đẹp số; video demo thể hiện các luồng đã chốt, gồm đăng nhập JWT/refresh (cả web lẫn Swagger UI), hạn mức và QR public có hạn hiệu lực. Không tuyên bố pass cho case chưa chạy.

## Bảng truy vết: REQ → UI/luồng hoặc MOD → ADR → TEST → TASK

Mọi REQ trong DOC-BA-001 v1.10 được liên kết ít nhất một UI/luồng hoặc module, một ADR, một TEST và một TASK. NFR-20 cùng AC-CREDIT-01..05 được truy vết riêng; test case bao phủ trực tiếp AC được nêu ở mục 9.

| REQ và nguồn | UI/luồng hoặc MOD | ADR liên quan | TEST | TASK |
|---|---|---|---|---|
| REQ-DATA-01 | A-01/A-02 readiness; MOD-002/003 | ADR-02, ADR-06 | TEST-01, TEST-03, TEST-04 | TASK-04, TASK-05 |
| REQ-DATA-02 | A-04; MOD-001/002 | ADR-05, ADR-06 | TEST-02, TEST-18 | TASK-02, TASK-04, TASK-11 |
| REQ-DATA-03 | S-03/S-04; MOD-002/005 | ADR-06, ADR-13 | TEST-03, TEST-07 | TASK-04, TASK-06, TASK-08 |
| REQ-DATA-04 | S-04/A-03; MOD-002/004 | ADR-02, ADR-06 | TEST-03, TEST-17 | TASK-04, TASK-10 |
| REQ-DATA-05 | S-04; MOD-002/004 | ADR-06, ADR-13 | TEST-03, TEST-08 | TASK-04, TASK-08 |
| REQ-DATA-06 | A-01/A-02; MOD-002/005 | ADR-06, ADR-13 | TEST-01, TEST-21 | TASK-04, TASK-05, TASK-06 |
| REQ-PERIOD-01 | A-02; MOD-003 | ADR-03, ADR-05 | TEST-05, TEST-16 | TASK-05, TASK-17 |
| REQ-PERIOD-02 | A-02/S-05; MOD-003/004 | ADR-03, ADR-09 | TEST-05, TEST-13, TEST-16 | TASK-05, TASK-09, TASK-17 |
| REQ-TERM-01 | A-05/S-07; MOD-003/004 | ADR-02, ADR-03 | TEST-06, TEST-19 | TASK-05, TASK-12 |
| REQ-ELIG-01 | S-03/S-04; MOD-004 | ADR-03, ADR-13 | TEST-07 | TASK-08, TASK-18 |
| REQ-PREREQ-01 | S-04; MOD-002/004 | ADR-02, ADR-13 | TEST-08 | TASK-04, TASK-08, TASK-18 |
| REQ-REG-01 | S-04/S-05; MOD-004 | ADR-02, ADR-03, ADR-13 | TEST-09 | TASK-08, TASK-18 |
| REQ-REG-02 | S-04/S-06; MOD-004/006 | ADR-03, ADR-13 | TEST-10, TEST-20 | TASK-08, TASK-13, TASK-18 |
| REQ-REG-03 | S-05; MOD-004 | ADR-02, ADR-03 | TEST-11 | TASK-08, TASK-09, TASK-18 |
| REQ-CAP-01 | S-03/A-03; MOD-004 | ADR-02, ADR-03 | TEST-12, TEST-17 | TASK-08, TASK-10, TASK-18 |
| REQ-CREDIT-01 | S-03/S-05/S-04; MOD-004/008 | ADR-03, ADR-11 | TEST-35 | TASK-07, TASK-08, TASK-09, TASK-18 |
| REQ-CAN-01 | S-05; MOD-004 | ADR-03, ADR-05 | TEST-13 | TASK-09, TASK-18 |
| REQ-CHANGE-01 | S-05/S-03; MOD-004 | ADR-03, ADR-13 | TEST-14 | TASK-09, TASK-18 |
| REQ-FAIL-01 | S-04/S-05; MOD-004 | ADR-02, ADR-03, ADR-08 | TEST-15 | TASK-08, TASK-09, TASK-18 |
| REQ-ADMIN-01 | A-02; MOD-003/007 | ADR-05, ADR-09 | TEST-16 | TASK-05, TASK-17 |
| REQ-ADMIN-02 | A-03; MOD-004/007 | ADR-02, ADR-05 | TEST-17 | TASK-10, TASK-17 |
| REQ-ADMIN-03 | A-03; MOD-004/007 | ADR-03, ADR-05, ADR-09 | TEST-17 | TASK-10, TASK-17 |
| REQ-ADMIN-04 | A-04; MOD-001/007 | ADR-05, ADR-09 | TEST-18, TEST-34 | TASK-02, TASK-11, TASK-17 |
| REQ-HIST-01 | S-05/S-07; MOD-004 | ADR-02, ADR-09, ADR-10 | TEST-19 | TASK-12, TASK-17 |
| REQ-SCHED-01 | S-06; MOD-006 | ADR-04, ADR-11 | TEST-20 | TASK-13, TASK-18 |
| REQ-SCHED-02 | S-04; MOD-002/006 | ADR-04, ADR-11 | TEST-20 | TASK-04, TASK-06, TASK-13, TASK-18 |
| REQ-FEE-01 | S-03/S-04; MOD-005 | ADR-13 | TEST-21 | TASK-06, TASK-18 |
| REQ-FEE-02 | S-03/S-04/S-08; MOD-005/006 | ADR-12, ADR-13 | TEST-21, TEST-23 | TASK-06, TASK-14, TASK-18 |
| REQ-AUDIT-01 | Admin mutation result; MOD-007 | ADR-09, ADR-11 | TEST-22 | TASK-17, TASK-18 |
| REQ-QR-01 | S-08/V-01; MOD-006 | ADR-03, ADR-05, ADR-12 | TEST-23, TEST-24, TEST-25 | TASK-14, TASK-15, TASK-18 |
| REQ-UI-01 | S-01..S-08, A-01..A-05, V-01; MOD-001..008 | ADR-01, ADR-05, ADR-11, ADR-15 | TEST-26, TEST-27, TEST-28, TEST-31, TEST-34, TEST-35 | TASK-01..TASK-18 |

### Truy vết NFR và kiểm chứng kiến trúc

| Nguồn/NFR | Test | Task chính |
|---|---|---|
| NFR-01..04 tải/capacity | TEST-12, TEST-29 | TASK-08, TASK-10, TASK-18 |
| NFR-05 toàn vẹn giao dịch | TEST-15, TEST-35 | TASK-08, TASK-09, TASK-18 |
| NFR-06/18 RTO/RPO | TEST-33 | TASK-03, TASK-16, TASK-18 |
| NFR-07/09 log/audit | TEST-22 | TASK-17, TASK-18 |
| NFR-08 quyền/PII | TEST-16..18, TEST-24, TEST-27, TEST-34 | TASK-02, TASK-10, TASK-11, TASK-15, TASK-18 |
| NFR-10 synthetic data | TEST-32 | TASK-04, TASK-18 |
| NFR-11 [Giả định] VND/rounding | TEST-21 | TASK-06, TASK-18 |
| NFR-12/13 responsive/trạng thái | TEST-26..28, TEST-35 | TASK-06, TASK-08, TASK-09, TASK-13, TASK-14, TASK-15, TASK-18 |
| NFR-14 C# | TEST-32 | TASK-01, TASK-18 |
| NFR-15 Docker Container | TEST-32 | TASK-03, TASK-18 |
| NFR-16 Argon2id | TEST-30 | TASK-02, TASK-18 |
| NFR-17 ASVS/HTTPS/CORS | TEST-31, TEST-34 | TASK-01..TASK-03, TASK-18 |
| NFR-19 lab/backup owner | TEST-28, TEST-32, TEST-33 | TASK-03, TASK-15, TASK-16, TASK-18 |
| NFR-20 JWT + refresh token và quyền hiện hành | TEST-34 | TASK-02, TASK-18 |

## Phụ lục A — Bảng bao phủ từng tiêu chí nghiệm thu

Mỗi ID AC bên dưới được nêu đầy đủ và trỏ tới ít nhất một TEST-xx; đây là kiểm tra phủ tiêu chí ở mức ID, không thay dữ liệu/kết quả mong đợi trong mục 9.

| Tiêu chí BA | TEST bao phủ |
|---|---|
| AC-ADMIN-01, AC-ADMIN-02 | TEST-16 |
| AC-ADMIN-03, AC-ADMIN-04, AC-ADMIN-05 | TEST-17 |
| AC-ADMIN-06, AC-ADMIN-07 | TEST-18 |
| AC-AUDIT-01, AC-AUDIT-02 | TEST-22 |
| AC-CAN-01, AC-CAN-02 | TEST-13 |
| AC-CAP-01, AC-CAP-02 | TEST-12 |
| AC-CREDIT-01, AC-CREDIT-02, AC-CREDIT-03, AC-CREDIT-04, AC-CREDIT-05 | TEST-35 |
| AC-CHANGE-01 | TEST-14 |
| AC-DATA-01, AC-DATA-02, AC-DATA-06, AC-DATA-11, AC-DATA-12 | TEST-01 |
| AC-DATA-03, AC-DATA-04 | TEST-02 |
| AC-DATA-05, AC-DATA-07, AC-DATA-08, AC-DATA-09, AC-DATA-10 | TEST-03 |
| AC-DATA-13 | TEST-04 |
| AC-ELIG-01, AC-ELIG-02, AC-ELIG-03 | TEST-07 |
| AC-FAIL-01, AC-FAIL-02 | TEST-15 |
| AC-FEE-01, AC-FEE-02, AC-FEE-03, AC-FEE-04, AC-FEE-05 | TEST-21 |
| AC-HIST-01, AC-HIST-02, AC-HIST-03, AC-HIST-04 | TEST-19 |
| AC-PERIOD-01, AC-PERIOD-02, AC-PERIOD-03, AC-PERIOD-04, AC-PERIOD-05, AC-PERIOD-06 | TEST-05 |
| AC-PREREQ-01, AC-PREREQ-02, AC-PREREQ-03 | TEST-08 |
| AC-QR-01, AC-QR-06 | TEST-23 |
| AC-QR-02, AC-QR-04, AC-QR-05, AC-QR-08 | TEST-24 |
| AC-QR-03, AC-QR-07 | TEST-25 |
| AC-REG-01, AC-REG-02 | TEST-09 |
| AC-REG-03, AC-REG-04 | TEST-11 |
| AC-SCH-01, AC-SCH-02, AC-SCH-03 | TEST-10 |
| AC-SCHED-01, AC-SCHED-02, AC-SCHED-03 | TEST-20 |
| AC-TERM-01, AC-TERM-02, AC-TERM-03 | TEST-06 |
| AC-UI-01, AC-UI-04 | TEST-26 |
| AC-UI-02, AC-UI-06 | TEST-27 |
| AC-UI-03, AC-UI-05 | TEST-28 |
