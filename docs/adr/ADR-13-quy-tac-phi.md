# ADR-13: Quy tắc học vụ tập trung trong domain services, phí cấu hình tách riêng

- **Bối cảnh:** REQ-ELIG-01, PREREQ-01, REG-01..03, FEE-01/02, DATA-06; [Giả định] FUT-02, NFR-11.
- **Phương án:** (A) Domain services/policy functions có test; phí là service riêng nhận dữ liệu nguồn; (B) luật rải trong UI/ORM hooks; (C) rule engine tổng quát.
- **Quyết định:** A. `RegistrationPolicy` kiểm scope, prerequisite, schedule, same-course; `FeeCalculator` implement công thức baseline, currency/rounding explicit; parameters/fee input gắn school year/source version. Không cho Admin sửa luật hoặc giá L2. Không dùng rule engine.
- **Chứng minh:** (1) SCN-06 môn ngoài ngành: một policy trả allowed; (2) SCN-07 đạt tiên quyết kỳ trước: policy lọc term; (3) SCN-10 K25 năm 1/2: calculator cho 1.1/1.2. UI-only khiến API bỏ luật; engine thêm phức tạp.
- **Giả định:** [Giả định] công thức không đổi trong một lần chạy; VND round đồng.
- **Sai khi:** trường thay đổi fee formulas/eligibility thường xuyên hoặc cần hiệu lực hồi tố; tín hiệu: hotfix nhiều nơi/giá lịch sử thay đổi bất ngờ.
- **Độ khó sửa:** dễ-vừa; policy interface giữ caller ổn định, versioning công thức có thể thêm.
- **Hệ quả:** luật có tên hàm và test bảng; không viết business rules trong Razor PageModel hay SQL ẩn; thay luật phải review trace tới REQ/CR.
- **Trạng thái:** đề xuất.
