## Mục tiêu thay đổi
<!-- Mô tả ngắn gọn PR này giải quyết tính năng hay lỗi nào. Gắn "Closes #số_issue" nếu có -->

## Phạm vi kỹ thuật
- [ ] API / Business logic (.NET)
- [ ] Thay đổi Database / EF Core Migration (PostgreSQL)
- [ ] Cập nhật Docker / cấu hình môi trường (`.env.example`)
- [ ] Cập nhật Postman collection

## Hướng dẫn kiểm thử (How to test)
<!-- Nêu rõ bước chạy migration (nếu có), endpoint và payload mẫu để người review tự kiểm tra lại -->
1. 
2. 

## Checklist trước khi yêu cầu duyệt
- [ ] Code biên dịch sạch (`dotnet build`) và chạy ổn với Docker Compose local
- [ ] Không chứa mật khẩu, API key, JWT secret hay file `.env` thật
- [ ] Đã cập nhật `.env.example` / Postman collection nếu có thay đổi contract hoặc biến môi trường
