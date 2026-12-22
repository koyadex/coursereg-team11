# ADR-08: Backup PostgreSQL và diễn tập restore

- **Bối cảnh:** NFR-05; NFR-06/NFR-18; REQ-FAIL-01.
- **Phương án:** (A) dump mã hóa mỗi 12 giờ + lưu ngoài host + cảnh báo backup cũ + restore diễn tập; (B) không backup vì demo; (C) HA/continuous PITR.
- **Quyết định:** A cho demo để đáp ứng RPO 24 giờ (NFR-18) và RTO 30 phút (NFR-06), có buffer cho một lượt backup trễ. Mỗi 12 giờ tạo dump PostgreSQL mã hóa và copy ra máy lưu trữ khác trong lab; kiểm tra tuổi backup và báo động nếu bản mới nhất vượt 12 giờ; giữ 30 ngày . Backup gồm DB (bao gồm audit 90 ngày) và manifest liên kết với app image/tag + migration version. Compose/config nằm version control; secret recovery được giữ tách biệt, mã hóa/kiểm soát truy cập. Không backup chỉ trên volume cùng host. Trước nghiệm thu diễn tập khôi phục full stack từ máy lab sạch theo SPIKE-02.
- **Chứng minh:** (1) app container restart: enrollment còn trong DB volume; (2) host mất: dựng app image/Compose, phục hồi DB và secrets từ nơi khác; (3) enrollment confirm sau backup gần nhất có thể mất, cửa sổ mục tiêu ≤12h dưới lịch chạy bình thường và tuyệt đối không quá 24h theo RPO nếu timer/alert được vận hành. HA/PITR thêm chi phí/vận hành không cần cho RPO demo; chỉ giữ backup trên host không đáp ứng mất toàn bộ host.
- **Giả định:** [Giả định] vị trí máy lưu backup/secret recovery trong lab chưa được chỉ định; nhóm dự án vận hành và giữ các bản backup theo NFR-19.
- **Sai khi:** full-stack restore không đạt 30 phút hoặc backup quá cũ khiến mất hơn 24 giờ dữ liệu; tín hiệu: rehearsal vượt một trong hai mốc, last-success age cảnh báo, secret/image/config không khôi phục được.
- **Độ khó sửa:** vừa; chuyển managed backup/PITR là khả thi nhưng phụ thuộc provider.
- **Hệ quả:** document backup, encryption key custody, off-host location, image/config restore và lệnh/runbook; không tuyên bố zero-loss do NFR-18 cho phép RPO 24 giờ khi mất toàn máy.
- **Trạng thái:** đề xuất.
