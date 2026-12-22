# Quy ước làm việc nhóm

Các thành viên cùng tuân thủ một luồng làm việc, bất kể phần việc được thực hiện trực tiếp hay có công cụ hỗ trợ. Không commit trực tiếp lên `main`.

## Branch

Tạo branch từ `main` mới nhất, mỗi branch phục vụ một task hoặc một sửa lỗi có phạm vi rõ:

- `feat/m1/task-01-scaffold-ci`
- `fix/m3/task-08-registration-race`
- `docs/human-facing-handbook`

Dùng tiền tố `feat/`, `fix/`, `docs/` hoặc `chore/`, theo sau là Mảng và mã task khi phù hợp. Không đưa nhiều Mảng vào cùng branch nếu chúng không cùng một thay đổi được phối hợp.

## Commit

Dùng Conventional Commits: `type(scope): mô tả ngắn`, viết động từ ở dạng chủ động và có thể thêm mã task. Ví dụ:

- `feat(m1): add project scaffold [TASK-01]`
- `feat(m1): add refresh token flow [TASK-02]`
- `feat(m1): add credit policy [TASK-07]`
- `fix(m3): serialize same-student registration [TASK-08]`
- `docs: normalize project handbook`

Mỗi commit nên gắn với một phần thay đổi có thể review. Không đưa secret, `.env` thật hoặc dữ liệu sinh viên thật vào commit.

## Pull request

1. Push branch riêng lên `origin`; không push commit lên `main`.
2. Mở pull request về `main`, ghi mục tiêu, task/REQ liên quan, file/module bị ảnh hưởng, lệnh kiểm tra đã chạy và kết quả.
3. Yêu cầu thành viên khác review; chủ sở hữu module review phần giao diện module của mình.
4. Chỉ merge khi CI đạt, review hoàn tất và các conflict đã được giải quyết. Sau merge, xóa branch đã hoàn tất.

## Phạm vi và xung đột

Mỗi task có một Mảng sở hữu theo [thiết kế](03-design.md). Không sửa file thuộc Mảng khác để tiện hoàn thành task. Nếu cần đổi contract hoặc chạm ranh giới chung, trao đổi với chủ sở hữu và cập nhật thiết kế trước.

Nếu branch có thay đổi ngoài phạm vi hoặc chưa rõ chủ sở hữu, dừng và làm rõ trước khi ghi đè, stash hoặc hoàn tác.
