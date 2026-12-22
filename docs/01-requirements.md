# CourseReg — Tài liệu yêu cầu nghiệp vụ

**Mã tài liệu:** DOC-BA-001

**Phiên bản:** 1.10 — bổ sung thời hạn hiệu lực QR kết hợp thu hồi theo version

**Trạng thái:** Baseline v1.10, cập nhật theo định hướng hoàn thiện đồ án IN4211

**Đối tượng sử dụng:** Chủ dự án và các thành viên phân tích, thiết kế, phát triển, kiểm thử, vận hành

## Cơ sở và nguồn truy vết

Các mã SRC dưới đây trỏ tới đề bài ban đầu, các quyết định đã xác nhận và những giả định được ghi rõ trong tài liệu.

| Mã nguồn | Cơ sở |
|---|---|
| SRC-01 | Nội dung chính thức trong đề bài ban đầu của dự án: đăng ký học phần trong đợt; chặn trùng lịch, vượt sĩ số, thiếu tiên quyết; phiếu đăng ký có QR để xác thực. |
| SRC-02 | Quyết định nghiệp vụ của Chủ dự án đã được chốt trong baseline này: phạm vi CourseReg, dữ liệu L2, vai trò, đăng ký, học kỳ, lịch, học phí, lịch sử và NFR. |
| SRC-03 | BA chuyển các quyết định SRC-01/SRC-02 thành yêu cầu có thể kiểm tra, tình huống biên và tiêu chí nghiệm thu. |
| SRC-04 | Mặc định chưa được xác nhận; phải giữ nhãn và rủi ro kèm theo, không được trình bày như luật của trường. |
| SRC-05 | Quyết định Chủ dự án về phiếu/QR: dùng làm chứng cứ đăng ký cho bên ngoài trường; bên giữ QR không cần tài khoản; tra cứu công khai chỉ qua QR; hiển thị trạng thái đăng ký hiện tại và thời điểm tra cứu, không hiển thị học phí. |
| SRC-06 | Quyết định Chủ dự án về frontend: có frontend cho Sinh viên, Admin và bên xác minh QR; web responsive cho máy tính/điện thoại, tiếng Việt, ưu tiên thao tác dễ hiểu, trạng thái/lỗi rõ và dùng được trên điện thoại. |
| SRC-07 | Chủ dự án xác nhận người ngoài trường quét QR sẽ mở trang xác minh web responsive bằng tiếng Việt, dễ đọc trên điện thoại. |
| SRC-08 | Mỗi lần danh sách môn đăng ký đổi thành công, QR cũ mất hiệu lực và hệ thống tạo QR mới cho danh sách mới. QR hết hiệu lực hoặc hết hạn không được xác minh; chỉ cho xuất phiếu mới khi còn ít nhất một lớp hiện hành. QR có thời hạn hiệu lực theo chính sách cấu hình (mặc định 30 ngày kể từ ngày xuất và không vượt quá thời điểm đóng học kỳ), đồng thời vẫn bị thu hồi ngay khi danh sách thay đổi. |
| SRC-09 | Bổ sung yêu cầu Chủ dự án về C#, Docker Container, Argon2id cho mật khẩu, và có bằng chứng nghiệm thu bảo mật liên quan OWASP, HTTPS và CORS (2026-12-21). |
| SRC-10 | Chủ dự án xác nhận RPO tối đa 24 giờ và RTO tối đa 30 phút khi mất toàn bộ máy chủ lưu trữ. |
| SRC-11 | Chủ dự án chấp nhận mục tiêu tải demo gồm tối đa 1.000 tài khoản Sinh viên, 200 lớp, 50 Sinh viên thao tác gần đồng thời; p95 xem danh sách/lịch ≤3 giây, p95 đăng ký/hủy ≤5 giây. |
| SRC-12 | Dữ liệu L2 của học kỳ đang chạy được đóng băng; thay đổi từ L2 chỉ được áp dụng khi nạp dữ liệu cho lần/kỳ tiếp theo, không cập nhật bộ dữ liệu đang vận hành. |
| SRC-13 | Bản demo chỉ dùng dữ liệu giả; không chuyển dữ liệu Sinh viên hoặc lịch sử đăng ký thật từ hệ thống cũ. Có thể nạp lịch sử giả để minh họa. |
| SRC-14 | Bản demo chỉ cần được truy cập trong mạng nội bộ/lab; không yêu cầu truy cập QR qua Internet công cộng. |
| SRC-15 | Nhóm dự án chịu trách nhiệm vận hành bản demo và giữ bản sao lưu. |
| SRC-16 | Chủ dự án xác nhận OWASP ASVS 5.0 Level 2, rà soát Top 10:2025 và không còn Critical/High chưa xử lý là mức nghiệm thu bảo mật. |
| SRC-17 | Chủ dự án xác nhận học lực không phải căn cứ hạn chế số tín chỉ Sinh viên đăng ký; Sinh viên không bị cấm đăng ký nhiều môn vì học lực kém (2026-12-21). |
| SRC-18 | Chủ dự án xác nhận khi lớp đầy thì từ chối đăng ký; không đưa Sinh viên vào danh sách chờ, và giữ quy tắc này cho bản demo (2026-12-21). |
| SRC-19 | Phân công Mảng 1 yêu cầu JWT và refresh token; Chủ dự án xác nhận đây là ràng buộc kỹ thuật, còn lựa chọn kiến trúc chi tiết thuộc Architect (2026-12-21). |
| SRC-20 | Chủ dự án xác nhận hạn mức tối đa chung là 20 tín chỉ ghi danh hiện hành mỗi học kỳ cho mọi Sinh viên; tổng sau khi thêm lớp không được vượt 20, còn hủy lớp làm giảm tổng (2026-12-21). |
| SRC-21 | Chủ dự án xác nhận giao diện luồng tìm lớp và lớp của tôi hiển thị tổng tín chỉ đang đăng ký; không cần hiển thị số tín chỉ còn lại và không phải số tín chỉ cần học để tốt nghiệp (2026-12-21). |

- META-01 Mọi yêu cầu, giả định, kịch bản và câu hỏi trong tài liệu đều có ID và nhãn nguồn. Các tiêu chí nghiệm thu mang nhãn vì đây là cách BA làm cho yêu cầu của khách hàng kiểm thử được.
- META-02 Đây là baseline nghiệp vụ hiện hành duy nhất; các bản nháp và tài liệu yêu cầu cũ không phải nguồn quyết định.
- META-03 Tài liệu này chốt ý nghĩa nghiệp vụ và dữ liệu logic. Nó không chọn cấu trúc bảng, định dạng truyền dữ liệu, endpoint, kiến trúc, cơ sở dữ liệu hay thư viện.

## 1. Bối cảnh và mục tiêu

- CTX-01 CourseReg là hệ thống đăng ký học phần ở phạm vi L3. Hệ thống không phải hệ thống quản lý toàn bộ hoạt động đào tạo của trường.
- CTX-02 L2 là nguồn cung cấp toàn bộ dữ liệu chuẩn bị cho CourseReg. L2 cung cấp dữ liệu đã chuẩn bị; các quy trình bên trong L2 nằm ngoài phạm vi CourseReg.
- CTX-03 Đồ án dùng bộ dữ liệu giả được chuẩn bị trước. CourseReg không cần kết nối trực tiếp thời gian thực tới L2.
- CTX-04 Mục tiêu là cho Sinh viên đăng ký lớp học phần đúng điều kiện, kiểm soát chỗ khi có yêu cầu đồng thời, cho xem lịch để cân nhắc và cho xem lịch sử đăng ký cuối cùng theo học kỳ.
- CTX-05 Phiếu có QR giúp bên ngoài trường kiểm tra lịch học được khai báo có khớp đăng ký thật trong CourseReg hay không. Bên ngoài không cần tài khoản. Mỗi lần danh sách ghi danh đổi thành công, QR cũ mất hiệu lực và một QR mới được tạo; chỉ QR ứng với danh sách hiện hành và còn hạn sử dụng mới được xác minh. QR có thời hạn hiệu lực cấu hình được (mặc định 30 ngày, không vượt quá thời điểm đóng học kỳ) và sẽ cần xuất lại phiếu khi hết hạn hoặc sau khi đổi danh sách.
- CTX-06 [Giả định] Đây là đồ án/demo, không phải cam kết vận hành production cho toàn trường. Nếu dùng dữ liệu thật hoặc triển khai cho trường, cần đánh giá lại riêng quyền riêng tư, vận hành và mức phục hồi.
- CTX-07 Dự án có frontend; UI/UX là mối quan tâm của Chủ dự án. Giao diện phục vụ Sinh viên, Admin và bên xác minh QR, là web responsive dùng được trên máy tính/điện thoại và hiển thị bằng tiếng Việt.

## 2. Phạm vi

### 2.1 Trong phạm vi

- SCOPE-IN-01 Nhận dữ liệu đã chuẩn bị về tổ chức, Sinh viên, môn, phạm vi được phép đăng ký, lớp học phần, lịch, sức chứa, đơn giá tín chỉ và kết quả môn đã Đạt.
- SCOPE-IN-02 Admin khai báo đợt theo niên khóa, học kỳ, nhóm Ngành/Khóa tuyển sinh và thời gian; có thể đóng đợt sớm.
- SCOPE-IN-03 Admin Khoa và Admin cấp cao quản lý các thao tác đăng ký trong phạm vi quyền; khóa/mở lớp; khóa/mở tài khoản Sinh viên; xem số chỗ của lớp.
- SCOPE-IN-04 Sinh viên đăng ký, hủy, xem lớp phù hợp, xem lịch của một lớp trước khi đăng ký, xem lịch sử đăng ký cuối cùng và xuất PDF lịch cá nhân.
- SCOPE-IN-05 Tính và hiển thị khoản học phí dự kiến cho từng môn; không thu tiền, không tổng hợp thành tổng học phí học kỳ.
- SCOPE-IN-06 Kiểm tra dữ liệu chuẩn bị có đủ và hợp lệ trước khi cho Admin mở đợt.
- SCOPE-IN-07 Sinh viên xuất phiếu đăng ký có QR; người ngoài trường mở trang xác minh responsive tiếng Việt để đối chiếu lịch đăng ký hiện hành. Mỗi lần danh sách ghi danh đổi thành công, QR cũ mất hiệu lực; chỉ xuất phiếu mới được khi còn ít nhất một lớp hiện hành.
- SCOPE-IN-08 Frontend web responsive cho Sinh viên, Admin và bên xác minh QR; hỗ trợ máy tính và điện thoại, ngôn ngữ tiếng Việt.
- SCOPE-IN-09 Nghiệm thu bản demo trong mạng nội bộ/lab; Internet công cộng không phải điều kiện bắt buộc. Nhóm dự án vận hành demo và giữ bản sao lưu.
- SCOPE-IN-10 Áp dụng hạn mức tối đa chung 20 tín chỉ ghi danh hiện hành cho mỗi Sinh viên trong từng học kỳ, không căn cứ học lực; hiển thị tổng tín chỉ đang đăng ký trong luồng tìm lớp và lớp của tôi [SRC-20, SRC-21].

### 2.2 Ngoài phạm vi

- SCOPE-OUT-01 CourseReg không lập kế hoạch mở môn, không quyết định môn nào được đưa vào kế hoạch đào tạo và không tạo/sửa/xóa môn hoặc lớp học phần.
- SCOPE-OUT-02 CourseReg không sửa tên/mã môn, tín chỉ, tiên quyết, phạm vi Ngành được phép, giảng viên, phòng, lịch, sức chứa hoặc đơn giá do L2 cung cấp.
- SCOPE-OUT-03 Không nhập điểm, quản lý bảng điểm, GPA, xét tốt nghiệp hay chỉnh sửa kết quả Đạt.
- SCOPE-OUT-04 Không thanh toán, thu học phí, quản lý công nợ hoặc chặn đăng ký theo nợ phí.
- SCOPE-OUT-05 Không có hàng chờ [SRC-18], ngoại lệ quyền riêng từng Sinh viên hoặc kiểm tra xung đột lịch dạy của giảng viên. Hạn mức tín chỉ chung được quy định tại SCOPE-IN-10; học lực không phải căn cứ hạn chế đăng ký [SRC-17].
- SCOPE-OUT-06 Không có tự tạo tài khoản Sinh viên. Tài khoản được chuẩn bị từ dữ liệu ngoài; Admin không tạo/sửa/xóa tài khoản Sinh viên và không sửa/xóa ghi danh của Sinh viên.
- SCOPE-OUT-07 Không kết nối trực tiếp thời gian thực tới L2 trong đồ án. Phương thức/định dạng nạp dữ liệu là nội dung cho Developer Specification.
- SCOPE-OUT-08 Không có vai trò Giảng viên/Staff độc lập trong baseline hiện tại. Tên “Admin Khoa” chỉ thể hiện quyền quản lý theo phạm vi Khoa, không hàm ý quyền nghiệp vụ giảng dạy.

### 2.3 Vùng xám

- SCOPE-GRAY-01 Luồng nghiệp vụ QR và việc có trang xác minh web responsive tiếng Việt đã được chốt. Định dạng PDF và bố cục cụ thể của phiếu/trang xác minh có thể được rà qua wireframe; cấu trúc API và mã lỗi thuộc Developer Specification.
- SCOPE-GRAY-02 Tài liệu chốt dữ liệu logic nhưng không chốt dữ liệu được nạp bằng seed, tệp hay một giao thức cụ thể. Việc chọn cách truyền dữ liệu thuộc Developer Specification, miễn giữ đúng các trường và luật ở đây.
- SCOPE-GRAY-03 Chi tiết bố cục màn hình, thành phần điều hướng và phong cách trình bày chưa được thiết kế. Luồng, trạng thái và tiêu chí nghiệm thu UI/UX dưới đây là hợp đồng nghiệp vụ; nhóm có thể đề xuất wireframe để Chủ dự án xem xét trước khi làm giao diện hoàn chỉnh.

## 3. Thuật ngữ nghiệp vụ

| ID | Thuật ngữ và định nghĩa |
|---|---|
| TERM-01 | **Niên khóa:** năm học của trường, ví dụ 2025–2026. |
| TERM-02 | **Học kỳ:** HK1 hoặc HK2 thuộc một niên khóa. Một học kỳ được nhận diện bằng cặp niên khóa + số học kỳ; không phải số thứ tự học kỳ trong lộ trình cá nhân của Sinh viên. |
| TERM-03 | **Khóa tuyển sinh / Khóa Sinh viên:** nhóm Sinh viên nhập học cùng năm, ví dụ K25. Đây là thuộc tính của tài khoản Sinh viên, không phải thuộc tính hạn chế của lớp học phần. |
| TERM-04 | **Khoa / Ngành:** cấu trúc Trường > Khoa > Ngành. Một Sinh viên có một Khoa, một Ngành chính và một Khóa tuyển sinh đang hoạt động trong CourseReg. |
| TERM-05 | **Môn học:** đối tượng có mã, tên, số tín chỉ, môn tiên quyết và phạm vi Khoa/Ngành được phép đăng ký. |
| TERM-06 | **Lớp học phần:** một lớp được mở cho một môn trong dữ liệu của học kỳ; có mã lớp, giảng viên, phòng, sức chứa và một hoặc nhiều buổi học. Các lớp khác nhau của cùng môn có thể trùng lịch. |
| TERM-07 | **Buổi học:** một lần học lặp hàng tuần, có thứ trong tuần, giờ bắt đầu và giờ kết thúc. Một lớp có thể có nhiều buổi, kể cả nhiều buổi cùng ngày. |
| TERM-08 | **Phạm vi môn được phép đăng ký:** một hoặc nhiều phạm vi Trường, Khoa hoặc Ngành. Phạm vi đặt ở môn và được mọi lớp của môn kế thừa; không ràng buộc theo Khóa tuyển sinh. |
| TERM-09 | **Đợt đăng ký:** một khoảng thời gian thuộc đúng một học kỳ, nhắm tới một hoặc nhiều nhóm Ngành + Khóa tuyển sinh. |
| TERM-10 | **Ghi danh hiện hành:** một lớp mà Sinh viên đã đăng ký thành công, chưa hủy, trong một học kỳ. |
| TERM-11 | **Kết quả môn đã Đạt:** bản ghi do L2 cung cấp, gắn Sinh viên, môn và học kỳ/niên khóa đã Đạt. CourseReg chỉ đọc các bản ghi Đạt; không cần bản ghi Không đạt. |
| TERM-12 | **Đóng vòng đăng ký học kỳ:** trạng thái khiến toàn bộ học kỳ chỉ còn xem; khác với việc một đợt kết thúc hoặc một lớp bị khóa. |
| TERM-13 | **Khóa lớp:** trạng thái của lớp ngăn tạo ghi danh mới. Trạng thái này không xóa ghi danh hiện hành hoặc tự giải phóng chỗ. |

## 4. Vai trò và quyền

| ID | Vai trò | Quyền |
|---|---|---|
| ROLE-01 | **Sinh viên** | Đăng nhập; xem và thao tác trên dữ liệu của chính mình; đăng ký/hủy theo điều kiện; xem lịch sử cuối cùng; xem lịch lớp trước khi đăng ký; xem học phí dự kiến từng môn; xuất PDF lịch cá nhân. |
| ROLE-02 | **Admin Khoa** | Quản lý các đợt và nhóm Ngành/Khóa trong Khoa được giao; xem sức chứa, số đang đăng ký và số chỗ còn của lớp trong phạm vi; khóa/mở tài khoản Sinh viên trong Khoa; khóa/mở lớp nếu toàn bộ phạm vi môn nằm trong Khoa đó. Không quản Khoa khác và không đóng vòng học kỳ toàn trường. |
| ROLE-03 | **Admin cấp cao** | Quản lý mọi Khoa/Ngành/Khóa; mở/đóng đợt ở mọi phạm vi; khóa/mở mọi lớp; khóa/mở mọi tài khoản Sinh viên; đóng vòng đăng ký học kỳ. |
| ROLE-04 | **Quyền tra tài khoản** | Admin chỉ cần tra mã SV, tên và trạng thái khóa để khóa/mở tài khoản. Màn tra cứu không hiển thị lịch sử đăng ký hay hồ sơ học vụ; Admin không có roster lớp. |
| ROLE-05 | **Tài khoản Admin** | Tài khoản Admin cấp cao và Admin Khoa được cấp sẵn trong dữ liệu demo; không có chức năng CourseReg để tạo/sửa/xóa Admin hoặc đổi phạm vi Admin. Rủi ro nếu trường cần tự quản trị danh sách Admin: phải bổ sung yêu cầu riêng. |
| ROLE-06 | **Phạm vi khóa lớp** | Admin Khoa chỉ khóa lớp nếu mọi phạm vi được phép của môn nằm trong Khoa đó. Môn được phép toàn Trường hoặc qua nhiều Khoa chỉ Admin cấp cao được khóa/mở. |
| ROLE-07 | **Bên xác minh bên ngoài** | Người ngoài trường có bản phiếu/QR được quét để xem thông tin đăng ký hiện tại ghi trên kết quả tra cứu. Không cần tài khoản; chỉ tra được qua QR, không có chức năng tìm kiếm sinh viên. |
| ROLE-08 | **Người dùng frontend** | Sinh viên và Admin dùng giao diện theo các quyền đã nêu; bên xác minh QR dùng trang công khai chỉ đọc. Giao diện không cấp quyền vượt quá ROLE-01 đến ROLE-07. |

## 5. Yêu cầu chức năng

### 5.1 Dữ liệu chuẩn bị và kiểm tra đầy đủ

#### REQ-DATA-01 **Mô tả:** L2 cung cấp bộ dữ liệu chuẩn bị trước khi mở đợt; trong đồ án không có kết nối trực tiếp thời gian thực. Dữ liệu phải gắn được với niên khóa/học kỳ mà Admin chọn.

**Quy tắc:** Dữ liệu chuẩn bị là đầu vào đọc-only của CourseReg. Bộ dữ liệu của học kỳ đang chạy được đóng băng; thay đổi L2 về lịch, sức chứa, giá hoặc phạm vi không được áp dụng giữa kỳ. Dữ liệu mới chỉ có hiệu lực khi nạp cho kỳ/lần vận hành tiếp theo. Admin chỉ cấu hình đợt và trạng thái vận hành do CourseReg sở hữu.

**Ngoại lệ:** Cách đóng gói, nạp và truyền dữ liệu chưa được chốt ở mức BA.

**Tiêu chí nghiệm thu:**

- AC-DATA-01 Cho trước học kỳ chưa có dữ liệu cần thiết, khi Admin yêu cầu mở đợt, thì hệ thống từ chối mở và chỉ rõ nhóm dữ liệu còn thiếu.
- AC-DATA-02 Cho trước dữ liệu đã đủ, khi Admin cấu hình đợt đúng học kỳ, thì đợt có thể được mở theo các luật thời gian và quyền.
- AC-DATA-13 Cho trước một học kỳ đang chạy đã nạp dữ liệu và có đợt đăng ký, khi L2 gửi phiên bản mới thay đổi lịch/sức chứa/giá/phạm vi, thì dữ liệu đang dùng không đổi; phiên bản mới chỉ được áp dụng cho kỳ/lần vận hành sau khi học kỳ hiện tại kết thúc.

#### REQ-DATA-02 **Mô tả:** Dữ liệu tổ chức và Sinh viên phải cho phép đối chiếu Khoa, Ngành và Khóa tuyển sinh.

**Trường nghiệp vụ:** mã SV, tên, Khoa, một Ngành chính, mã Khóa tuyển sinh và năm nhập học. Trạng thái khóa/mở là trạng thái CourseReg; Admin có quyền đổi trạng thái theo phạm vi.

**Tiêu chí nghiệm thu:**

- AC-DATA-03 Cho trước tài khoản có Khoa, Ngành và Khóa hợp lệ, khi hệ thống kiểm tra nhóm của đợt, thì Sinh viên được đối chiếu đúng một nhóm Ngành + Khóa.
- AC-DATA-04 Cho trước tài khoản thiếu Khoa, Ngành hoặc Khóa, khi kiểm tra quyền đăng ký, thì hệ thống không cấp quyền đăng ký dựa trên nhóm không xác định.

#### REQ-DATA-03 **Mô tả:** Dữ liệu môn theo học kỳ gồm mã môn, tên môn, số tín chỉ, danh sách mã môn tiên quyết và một hoặc nhiều phạm vi được phép đăng ký.

**Quy tắc phạm vi:** Toàn Trường bao gồm mọi Ngành; Khoa bao gồm mọi Ngành thuộc Khoa đó; Ngành bao gồm mọi Khóa tuyển sinh của Ngành đó. Nhiều phạm vi được hợp lại. Mọi lớp của một môn kế thừa cùng phạm vi; không có ngoại lệ riêng theo lớp.

**Ngoại lệ:** Môn thiếu phạm vi được phép hoặc mã môn tiên quyết không thể đối chiếu với dữ liệu môn hợp lệ do L2 cung cấp thì bộ dữ liệu chưa đủ để mở đợt. Môn tiên quyết không bắt buộc phải có lớp mở trong học kỳ hiện tại.

**Tiêu chí nghiệm thu:**

- AC-DATA-05 Cho trước môn có phạm vi Khoa F, khi Sinh viên thuộc một Ngành trong F đăng ký, thì điều kiện phạm vi môn được thỏa, bất kể Khóa tuyển sinh.
- AC-DATA-06 Cho trước môn thiếu phạm vi, khi Admin mở đợt, thì hệ thống từ chối vì dữ liệu môn không hợp lệ.

#### REQ-DATA-04 **Mô tả:** Dữ liệu lớp theo học kỳ gồm mã lớp, mã môn, một giảng viên chung, một phòng chung, sức chứa và danh sách buổi học hằng tuần. Mỗi buổi có thứ, giờ bắt đầu và giờ kết thúc.

**Quy tắc:** Lịch, giảng viên, phòng và sức chứa được khai báo sẵn từ L2; CourseReg không CRUD các trường đó. Mặc định lớp nạp vào nhận đăng ký; Admin có thể khóa/mở trạng thái nhận đăng ký. Lịch cách tuần và ngày học ngoại lệ không thuộc phạm vi.

**Tiêu chí nghiệm thu:**

- AC-DATA-07 Cho trước một lớp có nhiều buổi, khi hệ thống hiển thị lịch hoặc kiểm tra trùng, thì mọi buổi của lớp đều được dùng.
- AC-DATA-08 Cho trước lớp đã nạp, khi Admin xem lớp, thì Admin không thể sửa mã môn, giảng viên, phòng, giờ, sức chứa hoặc danh sách buổi.

#### REQ-DATA-05 **Mô tả:** Dữ liệu tiên quyết do L2 cung cấp dưới dạng danh sách các môn Sinh viên đã Đạt, mỗi bản ghi gồm mã SV, mã môn và niên khóa/học kỳ đã Đạt.

**Quy tắc:** Không cần nạp bản ghi Không đạt. Không có bản ghi Đạt nghĩa là tiên quyết chưa thỏa. Kết quả của chính học kỳ đang đăng ký không được xem là kết quả có trước.

**Tiêu chí nghiệm thu:**

- AC-DATA-09 Cho trước Sinh viên có bản ghi Đạt môn X ở học kỳ trước, khi đăng ký môn Y yêu cầu X, thì điều kiện X được thỏa.
- AC-DATA-10 Cho trước không có bản ghi Đạt X hoặc bản ghi X thuộc học kỳ đang đăng ký, khi đăng ký Y, thì điều kiện X không được thỏa.

#### REQ-DATA-06 **Mô tả:** L2 cung cấp một đơn giá gốc mỗi tín chỉ dùng chung toàn Trường cho mỗi niên khóa. Đơn giá có thể được cập nhật khi sang niên khóa mới; Admin CourseReg không được sửa.

**Quy tắc:** Niên khóa muốn mở đợt phải có đơn giá. Nếu thiếu, Admin không thể mở đợt.

**Tiêu chí nghiệm thu:**

- AC-DATA-11 Cho trước niên khóa chưa có đơn giá tín chỉ, khi Admin mở đợt thuộc niên khóa đó, thì hệ thống từ chối mở đợt.
- AC-DATA-12 Cho trước đơn giá đã có, khi Admin mở đợt, thì Admin không thể thay đổi đơn giá trong CourseReg.

### 5.2 Niên khóa, học kỳ và đợt

#### REQ-PERIOD-01 **Mô tả:** Mỗi đợt phải gắn với một học kỳ cụ thể của một niên khóa cụ thể. Admin khai báo niên khóa, HK1/HK2, một hoặc nhiều nhóm Ngành + Khóa tuyển sinh và thời điểm bắt đầu/kết thúc.

**Quy tắc:** Một học kỳ có thể có nhiều đợt. Nhiều nhóm được mở cùng khung giờ nếu Admin chọn rõ từng nhóm. Không có lựa chọn mặc định mở toàn Trường. Một nhóm có thể được mở ở đợt sau trong cùng học kỳ.

**Quy ước thời gian [Giả định]:** Múi giờ nghiệp vụ là Asia/Ho_Chi_Minh; cửa sổ là nửa mở [StartAt, EndAt): đúng StartAt được thao tác, đúng EndAt đã đóng. Cách này giúp xác định một thời điểm biên chỉ thuộc một trạng thái. Rủi ro nếu sai: thời điểm bắt đầu/kết thúc có thể được hiểu khác ở giao diện hoặc dữ liệu nhập.

**Tiêu chí nghiệm thu:**

- AC-PERIOD-01 Cho trước một đợt nhắm K24 Ngành A, khi Sinh viên K24 Ngành A thao tác trong thời gian mở, thì các điều kiện khác được kiểm tra bình thường.
- AC-PERIOD-02 Cho trước đợt không nhắm K25 Ngành A, khi Sinh viên K25 Ngành A thao tác, thì đợt đó không cấp quyền.
- AC-PERIOD-03 Cho trước hai đợt khác nhau cùng gắn HK2 niên khóa 2025–2026, khi Sinh viên đăng ký ở đợt sau, thì ghi danh vẫn thuộc cùng HK2 đó.
- AC-PERIOD-04 Cho trước thời điểm bằng StartAt/EndAt, khi Sinh viên đăng ký hoặc hủy, thì tại StartAt được phép và tại EndAt bị từ chối.

#### REQ-PERIOD-02 **Mô tả:** Admin có thể đóng đợt trước EndAt khi cần dừng toàn bộ thao tác của các nhóm được nhắm.

**Quy tắc:** Khi đợt đóng sớm, cả đăng ký mới và hủy đều bị chặn. Đóng đợt không tự đóng học kỳ; một đợt khác của cùng học kỳ có thể được mở sau.

**Tiêu chí nghiệm thu:**

- AC-PERIOD-05 Cho trước đợt đang mở và Admin có quyền đóng, khi Admin đóng sớm, thì đăng ký mới lẫn hủy đều bị từ chối ngay sau đó.
- AC-PERIOD-06 Cho trước học kỳ còn mở và đợt trước đã đóng, khi Admin tạo một đợt sau hợp lệ, thì nhóm mục tiêu có thể thao tác trở lại trong đợt mới.

#### REQ-TERM-01 **Mô tả:** Học kỳ có vòng đăng ký riêng; đóng vòng đăng ký của học kỳ làm dữ liệu học kỳ chỉ còn xem. Admin cấp cao phải đóng học kỳ trước khi mở đăng ký cho học kỳ kế tiếp.

**Quy tắc:** Kỳ HK1/HK2 được xác định theo niên khóa, không theo số thứ tự trong lộ trình K25. CourseReg không giới hạn một Khóa tuyển sinh ở HK8; nếu dữ liệu nguồn và Admin khai báo HK12 thì vẫn là một học kỳ hợp lệ. Lịch sử được nhóm theo niên khóa + học kỳ.

**Tiêu chí nghiệm thu:**

- AC-TERM-01 Cho trước học kỳ đã đóng, khi Sinh viên đăng ký hoặc hủy, thì hệ thống từ chối; khi xem lịch sử của mình, thì hệ thống trả dữ liệu chỉ đọc.
- AC-TERM-02 Cho trước học kỳ trước chưa đóng, khi Admin cấp cao yêu cầu mở học kỳ kế tiếp, thì hệ thống từ chối.
- AC-TERM-03 Cho trước học kỳ thuộc niên khóa 2025–2026, khi Sinh viên K25 xem lịch sử, thì mục được ghi theo niên khóa/học kỳ, không gắn nhãn “học kỳ thứ mấy của K25”.

### 5.3 Phạm vi được phép và tiên quyết

#### REQ-ELIG-01 **Mô tả:** Khi đăng ký, CourseReg đối chiếu Ngành của Sinh viên với phạm vi được phép của môn do L2 cung cấp. CourseReg thực thi dữ liệu được cung cấp nhưng không tự tạo chính sách đào tạo.

**Quy tắc:** Sinh viên phải vừa thuộc một nhóm Ngành + Khóa đang có đợt mở, vừa thuộc phạm vi Trường/Khoa/Ngành của môn. Sinh viên có thể đăng ký môn của Ngành khác nếu phạm vi môn cho phép Ngành của mình.

**Ngoại lệ:** Nếu L2 cung cấp phạm vi sai, CourseReg vẫn thực thi dữ liệu đã nhận; việc sửa chính sách/dữ liệu thuộc nguồn có thẩm quyền ngoài CourseReg.

**Tiêu chí nghiệm thu:**

- AC-ELIG-01 Cho trước môn được phép cho toàn Trường, khi Sinh viên thuộc bất kỳ Ngành nào có đợt phù hợp đăng ký, thì điều kiện phạm vi môn được thỏa.
- AC-ELIG-02 Cho trước môn chỉ được phép cho Ngành B, khi Sinh viên Ngành A đăng ký, thì đăng ký bị từ chối, trừ khi một phạm vi khác của môn bao gồm Ngành A.
- AC-ELIG-03 Cho trước Sinh viên có đợt mở nhưng Ngành không nằm trong phạm vi môn, khi gửi yêu cầu đăng ký, thì đăng ký bị từ chối.

#### REQ-PREREQ-01 **Mô tả:** Sinh viên chỉ đăng ký được môn Y khi đã Đạt mọi môn tiên quyết được khai báo cho Y trước học kỳ đang đăng ký.

**Quy tắc:** Nếu Y có X và Z thì phải có bản ghi Đạt trước kỳ cho cả X và Z. Không có bản ghi Đạt hoặc chỉ đăng ký X trong cùng học kỳ đều không thỏa.

**Tiêu chí nghiệm thu:**

- AC-PREREQ-01 Cho trước Y yêu cầu X và Z, khi Sinh viên chỉ có bản ghi Đạt X trước kỳ, thì đăng ký Y bị từ chối.
- AC-PREREQ-02 Cho trước Y yêu cầu X và Z, khi Sinh viên có bản ghi Đạt cả X và Z ở các kỳ trước, thì kiểm tra tiên quyết được thỏa.
- AC-PREREQ-03 Cho trước Sinh viên đăng ký X trong cùng kỳ, khi đăng ký Y cũng yêu cầu X, thì X trong cùng kỳ không thỏa tiên quyết.

### 5.4 Đăng ký, hủy và sức chứa

#### REQ-REG-01 **Mô tả:** Tạo ghi danh khi mọi điều kiện đăng ký đều hợp lệ.

**Quy tắc:** Tài khoản phải mở; niên khóa/học kỳ và nhóm phải đúng; có đợt phù hợp đang mở; môn cho phép Ngành; lớp đang nhận đăng ký và còn chỗ; mọi tiên quyết đã Đạt trước kỳ; không trùng lịch; chưa có lớp khác cùng môn trong học kỳ; tổng tín chỉ ghi danh hiện hành sau khi thêm lớp không vượt 20 trong học kỳ đó [SRC-20].

**Tiêu chí nghiệm thu:**

- AC-REG-01 Cho trước tất cả điều kiện đều hợp lệ, khi Sinh viên đăng ký lớp, thì có đúng một ghi danh hiện hành mới.
- AC-REG-02 Cho trước một điều kiện không hợp lệ, khi Sinh viên đăng ký, thì không tạo ghi danh một phần.

#### REQ-REG-02 **Mô tả:** Kiểm tra lịch học của các lớp mà cùng Sinh viên đang giữ.

**Quy tắc:** Hai buổi xung đột nếu cùng thứ và khoảng giờ giao nhau. Các buổi lặp hằng tuần; lớp khác nhau có thể trùng lịch trong danh sách chung. Không kiểm tra lịch dạy toàn cục của giảng viên.

**Quy ước biên [Giả định]:** Hai buổi nối tiếp đúng tại giờ kết thúc/bắt đầu không xung đột. Rủi ro nếu sai: nếu trường yêu cầu khoảng nghỉ tối thiểu giữa hai lớp, hệ thống có thể cho đăng ký lịch di chuyển không khả thi.

**Tiêu chí nghiệm thu:**

- AC-SCH-01 Cho trước hai lớp cùng Sinh viên chọn có buổi cùng thứ và khoảng giờ giao nhau, khi Sinh viên đăng ký lớp thứ hai, thì bị từ chối.
- AC-SCH-02 Cho trước hai buổi khác thứ hoặc chỉ chạm nhau tại giờ kết thúc/bắt đầu, khi kiểm tra, thì không bị coi là trùng.
- AC-SCH-03 Cho trước hai lớp chưa đăng ký có lịch trùng nhau, khi Sinh viên xem danh sách lớp, thì lớp không bị ẩn chỉ vì lịch của chúng trùng.

#### REQ-REG-03 **Mô tả:** Mỗi Sinh viên chỉ có tối đa một lớp còn hiệu lực của cùng môn trong cùng học kỳ, bất kể số đợt.

**Tiêu chí nghiệm thu:**

- AC-REG-03 Cho trước Sinh viên đã có lớp X của môn M trong học kỳ T, khi đăng ký lớp Y cũng của M trong T, thì bị từ chối dù lịch không trùng.
- AC-REG-04 Cho trước Sinh viên đã hủy lớp M trong một đợt, khi đợt phù hợp sau mở trong cùng học kỳ, thì có thể đăng ký lớp khác của M nếu mọi luật khác đạt.

#### REQ-CAP-01 **Mô tả:** Số ghi danh hiện hành của lớp không vượt sức chứa.

**Quy tắc:** Lớp đầy thì từ chối đăng ký; không có hàng chờ [SRC-18]. Hủy hợp lệ giải phóng chỗ ngay.

**Tiêu chí nghiệm thu:**

- AC-CAP-01 Cho trước lớp đã đầy, khi Sinh viên đăng ký, thì đăng ký bị từ chối và không tạo hàng chờ.
- AC-CAP-02 Cho trước còn đúng một chỗ và nhiều yêu cầu đến đồng thời, khi các yêu cầu được xử lý, thì tối đa một yêu cầu thành công và số ghi danh không vượt sức chứa.

#### REQ-CREDIT-01 **Mô tả:** Mỗi Sinh viên được đăng ký tổng cộng tối đa 20 tín chỉ còn hiệu lực trong mỗi học kỳ. Mức này giống nhau cho mọi Sinh viên và không phụ thuộc học lực.

**Quy tắc:** Tính tổng từ số tín chỉ của các lớp ghi danh hiện hành của Sinh viên trong cùng học kỳ. Chỉ chấp nhận đăng ký mới nếu tổng sau khi thêm lớp không vượt 20; tổng đúng 20 được phép. Lớp đã hủy không tính vào tổng. Không có hạn mức tối thiểu hoặc ngoại lệ cá nhân.

**Tiêu chí nghiệm thu:**

- AC-CREDIT-01 Cho trước Sinh viên đang có 18 tín chỉ trong học kỳ và đăng ký lớp 2 tín chỉ, khi mọi điều kiện khác hợp lệ, thì đăng ký thành công và tổng là 20.
- AC-CREDIT-02 Cho trước Sinh viên đang có 19 tín chỉ và gửi đăng ký lớp 2 tín chỉ, khi xử lý yêu cầu, thì đăng ký bị từ chối, tổng giữ nguyên 19 và giao diện nêu rõ vượt hạn mức 20 tín chỉ.
- AC-CREDIT-03 Cho trước Sinh viên có lớp ghi danh hiện hành, khi hủy lớp hợp lệ, thì tín chỉ của lớp bị hủy được trừ khỏi tổng; Sinh viên có thể đăng ký lớp khác nếu tổng sau đăng ký không vượt 20 và mọi điều kiện khác đạt.
- AC-CREDIT-04 Cho trước hai yêu cầu thêm lớp đồng thời cho cùng Sinh viên khi tổng hiện tại là 19 và hai lớp lần lượt có 1 và 2 tín chỉ, khi xử lý cả hai, thì tổng cuối không vượt 20 và không cả hai yêu cầu cùng thành công.
- AC-CREDIT-05 Cho trước Sinh viên có các mức học lực khác nhau nhưng cùng tổng tín chỉ và cùng điều kiện đăng ký, khi đăng ký lớp, thì cùng áp dụng hạn mức 20; học lực không làm đổi kết quả.

#### REQ-CAN-01 **Mô tả:** Hủy ghi danh của chính Sinh viên khi học kỳ chưa đóng và có đợt phù hợp đang mở.

**Quy tắc:** Lớp bị Admin khóa vẫn giữ người đã đăng ký. Sinh viên đã đăng ký lớp đó được hủy khi đợt phù hợp còn mở; khóa lớp không kéo dài thời hạn hủy. Sau EndAt, sau khi đợt đóng sớm hoặc sau khi học kỳ đóng, hủy bị chặn.

**Tiêu chí nghiệm thu:**

- AC-CAN-01 Cho trước lớp bị khóa nhưng Sinh viên có ghi danh và đợt phù hợp còn mở, khi Sinh viên hủy, thì ghi danh bị gỡ và một chỗ được giải phóng.
- AC-CAN-02 Cho trước đợt đã hết/đóng hoặc học kỳ đã đóng, khi Sinh viên hủy, thì ghi danh không đổi.

#### REQ-CHANGE-01 **Mô tả:** Đổi lớp là hủy lớp hiện tại rồi gửi yêu cầu đăng ký lớp mới như hai thao tác riêng.

**Ngoại lệ:** Nếu đăng ký lớp mới thất bại, CourseReg không tự khôi phục lớp đã hủy.

**Tiêu chí nghiệm thu:**

- AC-CHANGE-01 Cho trước Sinh viên hủy lớp A thành công rồi đăng ký lớp B thất bại, khi xem trạng thái, thì A vẫn đã hủy và B không được ghi danh.

#### REQ-FAIL-01 **Mô tả:** Trong lỗi ứng dụng/giao dịch khi kho dữ liệu vẫn hoạt động, đăng ký/hủy phải có kết quả toàn vẹn; không để trạng thái nửa chừng. Mất toàn bộ máy chủ/kho dữ liệu được quản lý riêng theo NFR-18.

**Quy tắc:** Nếu đã xác nhận thành công thì dữ liệu không được mất do sự cố. Nếu phản hồi mất và Sinh viên thử lại, hệ thống trả kết quả nhất quán, không tạo ghi danh/chỗ thứ hai.

**Tiêu chí nghiệm thu:**

- AC-FAIL-01 Cho trước lần đăng ký đầu đã được ghi nhận nhưng phản hồi bị mất, khi Sinh viên gửi lại yêu cầu, thì hệ thống nhận biết ghi danh đã tồn tại và không tăng số ghi danh lần hai.
- AC-FAIL-02 Cho trước một lỗi giữa chừng trước khi thao tác hoàn tất, khi đăng ký/hủy thất bại, thì ghi danh và số chỗ không ở trạng thái một phần.

### 5.5 Admin và trạng thái

#### REQ-ADMIN-01 **Mô tả:** Admin tạo/quản lý đợt trong phạm vi quyền; các nhóm được chọn rõ ràng.

**Quy tắc:** Admin Khoa chỉ quản các nhóm Ngành/Khóa trong Khoa mình. Admin cấp cao quản toàn Trường. Không có quyền mở toàn Trường mặc định; Admin phải chọn nhóm.

**Tiêu chí nghiệm thu:**

- AC-ADMIN-01 Cho trước Admin Khoa của Khoa F, khi Admin chọn nhóm thuộc F, thì có thể cấu hình đợt; khi chọn nhóm ở Khoa khác, thì bị từ chối.
- AC-ADMIN-02 Cho trước một đợt nhắm nhiều nhóm thuộc một Khoa, khi Admin Khoa hợp lệ mở đợt, thì mọi nhóm được chọn có cùng thời gian hiệu lực.

#### REQ-ADMIN-02 **Mô tả:** Admin xem sức chứa tối đa, số ghi danh hiện hành, số chỗ còn lại và trạng thái nhận đăng ký của từng lớp.

**Quy tắc:** Đây là số liệu tổng hợp; Admin không xem danh sách Sinh viên của lớp và không sửa ghi danh.

**Tiêu chí nghiệm thu:**

- AC-ADMIN-03 Cho trước lớp có sức chứa, ghi danh và trạng thái nhất định, khi Admin trong phạm vi xem lớp, thì các số liệu tổng hợp phản ánh số ghi danh hiện hành và số chỗ còn.

#### REQ-ADMIN-03 **Mô tả:** Admin khóa/mở trạng thái nhận đăng ký của lớp.

**Quy tắc:** Lớp khóa từ chối mọi đăng ký mới, kể cả từ Sinh viên đã đăng ký lớp trước đó. Lớp khóa không xóa ghi danh và không giảm số chỗ đang dùng. Admin có quyền trong phạm vi theo ROLE-06.

**Tiêu chí nghiệm thu:**

- AC-ADMIN-04 Cho trước lớp đang mở và có ghi danh, khi Admin khóa, thì đăng ký mới bị từ chối, ghi danh cũ vẫn tồn tại, và lớp không bị sửa dữ liệu gốc.
- AC-ADMIN-05 Cho trước sự cố đã được xử lý, khi Admin có quyền mở lại lớp, thì lớp nhận đăng ký mới trở lại nếu đợt và các luật khác còn cho phép.

#### REQ-ADMIN-04 **Mô tả:** Admin khóa/mở tài khoản Sinh viên theo phạm vi.

**Quy tắc:** Admin Khoa chỉ tra và khóa/mở Sinh viên thuộc Khoa mình; Admin cấp cao thao tác toàn Trường. Tài khoản khóa không dùng được chức năng Sinh viên; ghi danh hiện hành không bị xóa và vẫn chiếm chỗ. Tài khoản khóa không thể tự hủy ghi danh.

**Tài khoản:** Sinh viên không tự tạo tài khoản; Admin không có quyền tạo/sửa/xóa tài khoản hay sửa ghi danh.

**Tiêu chí nghiệm thu:**

- AC-ADMIN-06 Cho trước Sinh viên bị khóa, khi đăng nhập hoặc gửi thao tác Sinh viên, thì thao tác bị từ chối và ghi danh hiện hành không bị xóa.
- AC-ADMIN-07 Cho trước Admin Khoa, khi tra tài khoản trong Khoa, thì chỉ thấy mã SV, tên, trạng thái khóa; không thấy lịch sử đăng ký hoặc hồ sơ học vụ.

### 5.6 Lịch sử, lịch cá nhân và xem lớp

#### REQ-HIST-01 **Mô tả:** Sinh viên xem các lớp đang đăng ký của học kỳ đang mở và lịch sử kết quả cuối cùng của các học kỳ đã đóng, nhóm theo niên khóa + học kỳ.

**Quy tắc:** Với học kỳ đang mở, Sinh viên xem các ghi danh hiện hành như tình trạng đăng ký hiện tại; đây chưa phải kết quả lịch sử cuối cùng. Khi học kỳ đóng, kết quả cuối cùng là các lớp còn ghi danh hiệu lực tại thời điểm đóng. Kết quả đó được giữ trong suốt thời gian tài khoản Sinh viên tồn tại. Không lưu chuỗi thao tác đăng ký/hủy. Nếu A bị hủy rồi B còn hiệu lực lúc đóng kỳ, lịch sử chỉ có B. Nếu lúc đóng kỳ không còn lớp nào, không tạo mục lịch sử cho kỳ đó. Học kỳ đóng chỉ đọc. Xóa tài khoản không phải chức năng Admin CourseReg.

**Tiêu chí nghiệm thu:**

- AC-HIST-01 Cho trước A được đăng ký rồi hủy, B được đăng ký và còn hiệu lực lúc Admin đóng học kỳ, khi Sinh viên xem lịch sử học kỳ đã đóng, thì chỉ hiển thị B.
- AC-HIST-02 Cho trước một học kỳ đã đóng và không còn ghi danh nào lúc đóng, khi Sinh viên xem các học kỳ có lịch sử, thì học kỳ đó không xuất hiện.
- AC-HIST-03 Cho trước lịch sử có dữ liệu, khi Sinh viên yêu cầu lịch sử của mã SV khác, thì hệ thống không trả dữ liệu của người khác.
- AC-HIST-04 Cho trước một học kỳ đã có ghi danh cuối cùng và tài khoản Sinh viên vẫn tồn tại, khi các học kỳ sau được mở/đóng, thì lịch sử học kỳ cũ vẫn còn xem được và không bị xóa theo log 90 ngày.

#### REQ-SCHED-01 **Mô tả:** Sinh viên xuất PDF lịch cá nhân từ các lớp đăng ký thành công còn hiệu lực trong học kỳ được xem.

**Quy tắc:** Lớp chưa đăng ký không xuất hiện. Lớp đã hủy không xuất hiện. PDF là lịch học, không gồm khoản học phí.

**Tiêu chí nghiệm thu:**

- AC-SCHED-01 Cho trước Sinh viên có nhiều lớp hiệu lực và một lớp ứng viên chưa đăng ký, khi xuất PDF, thì chỉ các lớp hiệu lực cùng buổi học được đưa vào.
- AC-SCHED-02 Cho trước lớp bị hủy trước lúc xuất PDF, khi tạo PDF mới, thì lớp đó không xuất hiện.

#### REQ-SCHED-02 **Mô tả:** Trước khi đăng ký, Sinh viên xem riêng lịch của một lớp ứng viên.

**Quy tắc:** Xem lịch không tạo ghi danh và không giữ chỗ. Sinh viên tự cân nhắc tần suất học; CourseReg chỉ áp dụng các luật đăng ký đã chốt.

**Tiêu chí nghiệm thu:**

- AC-SCHED-03 Cho trước lớp ứng viên chưa đăng ký, khi Sinh viên xem lịch lớp, thì chỉ lịch lớp đó được trả; số chỗ không thay đổi và lớp không xuất hiện trong lịch cá nhân như ghi danh.

### 5.7 Học phí dự kiến

#### REQ-FEE-01 **Mô tả:** Tính khoản dự kiến cho mỗi môn từ số tín chỉ, đơn giá chung của niên khóa và hệ số theo năm Khóa tuyển sinh.

**Quy tắc:** Năm Khóa = năm bắt đầu của niên khóa đăng ký − năm nhập học của Khóa + 1. Hệ số hiện tại = 1,0 + 0,1 × năm Khóa. Năm 1 là 1,1; năm 2 là 1,2. Hệ số tăng theo Khóa, không theo tiến độ cá nhân; học chậm/bảo lưu không thay hệ số.

**EX-FEE-01 Ví dụ:** K25 trong niên khóa 2025–2026 là năm 1, hệ số 1,1; K25 trong 2026–2027 là năm 2, hệ số 1,2.

**Tiêu chí nghiệm thu:**

- AC-FEE-01 Cho trước môn 3 tín chỉ, niên khóa có đơn giá 500.000 VND/tín chỉ và Sinh viên năm Khóa 1, khi tính khoản dự kiến, thì kết quả trước làm tròn là 3 × 500.000 × 1,1.
- AC-FEE-02 Cho trước cùng môn và đơn giá, khi Sinh viên năm Khóa 2 xem khoản dự kiến, thì hệ số là 1,2.

#### REQ-FEE-02 **Mô tả:** Sinh viên xem khoản dự kiến từng môn; không cộng tổng học phí học kỳ.

**Quy tắc:** Khoản phí là thông tin dự kiến, không phải hóa đơn. Không thu tiền, không kiểm tra công nợ và không chặn đăng ký vì nợ phí. Giá không nằm trong PDF lịch. Đơn giá được nạp từ L2, Admin không sửa.

**Tiêu chí nghiệm thu:**

- AC-FEE-03 Cho trước Sinh viên và môn có dữ liệu giá hợp lệ, khi xem môn, thì khoản dự kiến riêng của môn được hiển thị theo năm Khóa của Sinh viên.
- AC-FEE-04 Cho trước nhiều lớp/môn Sinh viên đã chọn, khi xem khoản phí, thì không có tổng cộng học phí học kỳ.
- AC-FEE-05 Cho trước đơn giá niên khóa chưa có, khi Admin mở đợt, thì đợt bị từ chối theo AC-DATA-11.

### 5.8 Ghi log và QR

#### REQ-AUDIT-01 **Mô tả:** Lưu log thao tác Admin và lỗi hệ thống trong 90 ngày để hỗ trợ xử lý sự cố.

**Quy tắc:** Log Admin ghi tối thiểu ai thao tác, thời điểm, loại thao tác, đối tượng và kết quả. Theo cách hiểu “chỉ thao tác Admin và lỗi hệ thống”, không giữ nhật ký từng yêu cầu đăng ký/hủy của Sinh viên, dù thành công hay bị từ chối theo luật nghiệp vụ; log lỗi chỉ dành cho sự cố vận hành/hệ thống. Log không thay thế lịch sử đăng ký cuối kỳ.

**Tiêu chí nghiệm thu:**

- AC-AUDIT-01 Cho trước Admin thay đổi trạng thái đợt/lớp/tài khoản, khi thao tác hoàn tất hoặc thất bại, thì có log nhận diện thao tác và kết quả.
- AC-AUDIT-02 Cho trước log quá 90 ngày, khi áp dụng chính sách lưu giữ, thì log được phép xóa; lịch sử đăng ký cuối kỳ không bị xóa theo chính sách log.

#### REQ-QR-01 **Mô tả:** Sinh viên có thể xuất phiếu đăng ký học phần có QR để gửi cho bên ngoài trường (ví dụ đơn vị thực tập). Bên nhận quét QR để kiểm tra thông tin đăng ký hiện tại của Sinh viên trong CourseReg.

**Quy tắc:** Phiếu hiển thị họ tên, MSSV, học kỳ, danh sách lớp/học phần, lịch học và thời điểm hết hạn tại thời điểm xuất; bên nhận không cần đăng nhập và không có chức năng tìm kiếm/tra cứu sinh viên khác. Trang xác minh của QR đang hiệu lực hiển thị họ tên, MSSV, học kỳ, danh sách lớp/học phần và lịch học thuộc danh sách ghi danh hiện hành, cùng thời điểm tra cứu; không hiển thị học phí. Mỗi lần danh sách ghi danh thay đổi thành công, QR trước đó mất hiệu lực và hệ thống tạo QR mới cho danh sách mới. Yêu cầu bị từ chối hoặc gửi lại một thao tác đã thành công mà không làm đổi danh sách không làm QR mất hiệu lực. QR có thời hạn hiệu lực cấu hình được (mặc định 30 ngày kể từ ngày xuất và không vượt quá thời điểm đóng học kỳ); khi hết hạn, QR không còn được xác minh dù danh sách chưa đổi và Sinh viên phải xuất phiếu mới. QR hết hiệu lực, hết hạn hoặc sai chỉ hiện thông báo chung, không lộ họ tên, MSSV, lớp hoặc lịch. Nếu Sinh viên hủy lớp cuối cùng, QR trước đó mất hiệu lực và không thể xuất phiếu mới cho tới khi có ít nhất một lớp hiện hành. Mã QR không chứng minh người đang cầm giấy là chính Sinh viên. Phiếu ghi thời điểm xuất; trang xác minh ghi riêng thời điểm tra cứu.

**Giả định trình bày:** [Giả định] Phiếu được xuất thành tệp PDF có thể tải xuống và in. Rủi ro nếu sai: cần đổi định dạng phiếu và cách người dùng lưu/in tài liệu.

**Tiêu chí nghiệm thu:**

- AC-QR-01 Cho trước Sinh viên có ít nhất một ghi danh hiện hành trong học kỳ, khi Sinh viên xuất phiếu, thì phiếu có họ tên, MSSV, học kỳ, danh sách lớp/học phần, lịch học, số tín chỉ từng lớp, tổng tín chỉ, thời điểm xuất và QR đang hiệu lực mở đúng trang xác minh của Sinh viên/học kỳ.
- AC-QR-02 Cho trước QR mới nhất đang hiệu lực được quét bởi người không có tài khoản, khi trình duyệt mở trang xác minh web bằng tiếng Việt, thì trang hiển thị họ tên, MSSV, học kỳ, các lớp/học phần và lịch học trong danh sách ghi danh hiện hành cùng thời điểm tra cứu; không yêu cầu đăng nhập và không hiển thị học phí.
- AC-QR-03 Cho trước Sinh viên có phiếu đã xuất rồi thêm hoặc hủy lớp thành công, khi người nhận quét QR trên phiếu cũ, thì trang chỉ báo phiếu không còn hiệu lực; QR mới nhất được dùng để xác minh danh sách mới.
- AC-QR-04 Cho trước QR sai, QR cũ đã bị thay thế hoặc QR không còn được CourseReg công nhận, khi người nhận quét, thì trang chỉ hiện thông báo chung phiếu không còn hiệu lực và không lộ họ tên, MSSV, lớp hay lịch.
- AC-QR-05 Cho trước người không có tài khoản chỉ biết MSSV của một Sinh viên, khi thử tìm thông tin mà không có QR hợp lệ, thì không thể tra cứu hồ sơ đăng ký của Sinh viên đó.
- AC-QR-06 Cho trước Sinh viên hủy thành công lớp cuối cùng, khi Sinh viên mở chức năng xuất phiếu, thì phiếu mới không thể xuất được; QR cũ đã mất hiệu lực và người quét chỉ thấy thông báo chung không tiết lộ dữ liệu.
- AC-QR-07 Cho trước Sinh viên có QR đang hiệu lực, khi yêu cầu thêm/hủy bị từ chối hoặc một lần gửi lại không làm đổi danh sách ghi danh, thì QR hiện hành vẫn được xác minh và cho thấy cùng danh sách.
- AC-QR-08 Cho trước QR đúng chữ ký và đúng phiên bản hiện hành nhưng đã quá thời điểm hết hạn (mặc định 30 ngày kể từ ngày xuất hoặc sau khi học kỳ đóng), khi người nhận quét QR, thì trang chỉ hiện thông báo chung phiếu không còn hiệu lực và không lộ họ tên, MSSV, lớp hay lịch; Sinh viên xuất phiếu mới sẽ nhận QR còn hạn nếu vẫn còn lớp hiện hành.

#### REQ-UI-01 **Mô tả:** CourseReg có frontend web responsive bằng tiếng Việt cho Sinh viên, Admin và bên xác minh QR, dùng được trên máy tính và điện thoại. UI/UX cần dễ dùng, làm rõ trạng thái thao tác và lỗi, đồng thời hỗ trợ sử dụng trên điện thoại.

**Quy tắc:** Frontend cung cấp các luồng nghiệp vụ theo quyền đã ghi tại ROLE-01 đến ROLE-08. Frontend không tự đặt luật đăng ký khác; kết quả và quyền phải khớp cùng các quy tắc nghiệp vụ của CourseReg. Bên xác minh QR không đăng nhập và chỉ xem dữ liệu được REQ-QR-01 cho phép.

**Tiêu chí nghiệm thu:**

- AC-UI-01 Cho trước Sinh viên đã đăng nhập hợp lệ, khi dùng frontend, thì có thể xem lớp/lịch, đăng ký/hủy, xem đăng ký hiện tại và lịch sử, xem học phí dự kiến từng môn, xuất lịch cá nhân và xuất phiếu QR theo các luật nghiệp vụ tương ứng.
- AC-UI-02 Cho trước Admin đã đăng nhập, khi dùng frontend, thì chỉ thấy và thực hiện thao tác được phép theo vai trò Admin cấp cao hoặc Admin Khoa; yêu cầu vượt quyền bị từ chối.
- AC-UI-03 Cho trước người ngoài trường có QR hợp lệ, khi mở liên kết bằng điện thoại, thì xem được kết quả hiện hành theo AC-QR-02 mà không cần đăng nhập; không có chức năng tìm sinh viên bằng MSSV.
- AC-UI-04 Cho trước thao tác đang xử lý, thành công, thất bại hoặc không có dữ liệu, khi kết quả được hiển thị, thì giao diện phân biệt trạng thái và đưa thông báo bằng tiếng Việt dễ hiểu; lỗi từ chối đăng ký không được trình bày như thành công.
- AC-UI-05 Cho trước màn hình ở kích thước viewport rộng ít nhất 360 CSS px, khi người dùng thực hiện các luồng chính Sinh viên và xác minh QR, thì nút và thông tin cần thiết không bị cắt hoặc che khuất; thao tác chính dùng được mà không cần màn hình desktop.
- AC-UI-06 Cho trước Admin có quyền tương ứng, khi dùng frontend, thì có thể quản lý đợt, trạng thái nhận đăng ký của lớp, trạng thái tài khoản Sinh viên, số chỗ và việc đóng học kỳ theo quyền trong ROLE-02/ROLE-03.
- AC-UI-07 Cho trước Sinh viên xem luồng tìm lớp hoặc lớp của tôi, khi xem một học kỳ, thì giao diện hiển thị tổng tín chỉ của các lớp đang đăng ký trong học kỳ đó; không hiển thị số tín chỉ còn lại hay số tín chỉ cần học để tốt nghiệp.

## 6. Yêu cầu phi chức năng

| ID | Yêu cầu đo được |
|---|---|
| NFR-01 | Bản demo hỗ trợ bộ dữ liệu tối đa 1.000 tài khoản Sinh viên và 200 lớp học phần. |
| NFR-02 | Bản demo đáp ứng 50 Sinh viên thao tác gần đồng thời; đây là mục tiêu cho demo, không phải cam kết production. |
| NFR-03 | Trong phạm vi NFR-01/NFR-02, p95 xem danh sách/xem lịch ≤3 giây; p95 đăng ký/hủy ≤5 giây. |
| NFR-04 | Số ghi danh hiện hành không bao giờ vượt sức chứa; khi tranh chỗ cuối, tối đa một yêu cầu thành công. Không hứa thông lượng production. |
| NFR-05 | Trong lỗi ứng dụng/giao dịch khi kho dữ liệu còn hoạt động, mất dữ liệu sau khi CourseReg xác nhận đăng ký/hủy thành công: 0; thao tác lỗi giữa chừng không để trạng thái nghiệp vụ một phần. Mất máy chủ/kho dữ liệu hoàn toàn được đo riêng ở NFR-18. |
| NFR-06 | Sau sự cố mất toàn bộ máy chủ lưu trữ, phải khôi phục dịch vụ trong tối đa 30 phút (RTO 30 phút). |
| NFR-07 | Giữ log thao tác Admin và lỗi hệ thống trong 90 ngày; không đưa lịch sử từng lần Sinh viên đăng ký/hủy thành công vào log này. |
| NFR-08 | Số bản ghi cá nhân trả sai cho Sinh viên khác hoặc ngoài phạm vi Admin: 0. Yêu cầu xem/ghi phải tuân ROLE-01 đến ROLE-07; phản hồi QR chỉ trả các trường được REQ-QR-01 cho phép. |
| NFR-09 | Mọi thao tác Admin thay đổi trạng thái nghiệp vụ phải truy được người thực hiện, thời điểm, đối tượng và kết quả trong thời gian log còn hạn. |
| NFR-10 | Dữ liệu demo là dữ liệu giả; không sử dụng thông tin cá nhân thật của Sinh viên trong đồ án. |
| NFR-11 [Giả định] | Tiền tệ hiển thị là VND và số tiền được làm tròn đến đồng gần nhất. Rủi ro: nếu chính sách tài chính yêu cầu bậc làm tròn khác, khoản hiển thị sẽ khác. |
| NFR-12 [Giả định] | Các luồng chính của Sinh viên, Admin và xác minh QR phải dùng được ở viewport rộng ít nhất 360 CSS px; thông tin và nút thao tác thiết yếu không bị cắt hoặc che khuất. Rủi ro: nếu cần hỗ trợ màn hình nhỏ hơn, cần điều chỉnh thiết kế và kiểm thử thiết bị. |
| NFR-13 | 100% thao tác frontend đã kết thúc phải hiển thị trạng thái thành công, thất bại hoặc không có dữ liệu rõ bằng tiếng Việt; lỗi nghiệp vụ không được trình bày như thao tác thành công. |
| NFR-14 | Mã ứng dụng backend và frontend phải viết bằng C#; nghiệm thu bằng cách kiểm tra mã nguồn của ứng dụng. |
| NFR-15 | Phần mềm phải chạy trong Docker Container; nghiệm thu bằng cách dựng và chạy ứng dụng từ gói container được bàn giao. |
| NFR-16 | 100% mật khẩu tài khoản lưu trong kho dữ liệu phải được băm bằng Argon2id với salt riêng; không lưu mật khẩu dạng đọc được. Nghiệm thu bằng kiểm tra cấu hình/định dạng lưu và xác minh đăng nhập, không dùng mật khẩu thật làm dữ liệu kiểm thử. |
| NFR-17 | Trước bàn giao phải có bằng chứng kiểm tra các kiểm soát áp dụng của OWASP ASVS 5.0 Level 2, đã rà soát OWASP Top 10:2025, không còn finding Critical/High chưa xử lý, và các kiểm tra HTTPS/CORS đều đạt. Nghiệm thu bằng ma trận bằng chứng và kết quả kiểm tra có lưu lại. |
| NFR-18 | Khi mất toàn bộ máy chủ lưu trữ, chấp nhận mất tối đa 24 giờ dữ liệu đã xác nhận (RPO 24 giờ); mục tiêu khôi phục dịch vụ là tối đa 30 phút theo NFR-06 (RTO 30 phút). |
| NFR-19 | Nhóm dự án chịu trách nhiệm vận hành bản demo và giữ các bản sao lưu; nghiệm thu luồng QR trong mạng nội bộ/lab, không yêu cầu truy cập Internet công cộng. |
| NFR-20 | Luồng xác thực người dùng đã đăng nhập phải sử dụng JWT và refresh token. Nghiệm thu bằng kiểm tra luồng xác thực dùng hai loại token này; vòng đời và cách quản lý token do Architect quy định, đồng thời phải giữ quyền truy cập theo ROLE-01..08 và NFR-08. |

## 7. Kịch bản nghiệp vụ then chốt — nghiệm thu QA

### SCN-01 Tranh chỗ cuối

- **Cho trước:** Lớp còn đúng một chỗ; nhiều Sinh viên đều đủ điều kiện và có đợt đang mở.
- **Khi:** Các Sinh viên gửi yêu cầu đăng ký gần như đồng thời.
- **Thì:** Tối đa một ghi danh thành công; số ghi danh không vượt sức chứa; không tạo hàng chờ.

### SCN-02 Phản hồi bị mất sau khi đã ghi nhận

- **Cho trước:** Yêu cầu đăng ký đã được ghi nhận thành công nhưng Sinh viên không nhận được phản hồi.
- **Khi:** Sinh viên gửi lại yêu cầu.
- **Thì:** Hệ thống nhận biết kết quả đã có; không tạo ghi danh/chỗ thứ hai và cho Sinh viên biết trạng thái nhất quán.

### SCN-03 Khóa lớp trong đợt đang mở

- **Cho trước:** Lớp có ghi danh hiện hành và đợt vẫn mở.
- **Khi:** Admin có thẩm quyền khóa lớp.
- **Thì:** Mọi đăng ký mới vào lớp bị từ chối; ghi danh hiện hữu và số chỗ đang dùng còn nguyên; sinh viên hiện hữu vẫn được hủy trong thời gian đợt phù hợp mở.

### SCN-04 Hết đợt khi lớp đang khóa

- **Cho trước:** Lớp khóa và Sinh viên đã đăng ký lớp.
- **Khi:** Đợt phù hợp kết thúc, đóng sớm hoặc học kỳ đóng.
- **Thì:** Sinh viên chỉ xem được; hủy bị từ chối cho đến khi có đợt hợp lệ tiếp theo trong cùng học kỳ còn mở, nếu học kỳ chưa đóng.

### SCN-05 Phạm vi Admin và môn dùng chung

- **Cho trước:** Admin Khoa F quản mọi Ngành/Khóa thuộc F; môn chỉ cho F đăng ký.
- **Khi:** Admin Khoa khóa một lớp của môn đó.
- **Thì:** Cho phép vì ảnh hưởng nằm trọn trong F. Nếu môn cho toàn Trường hoặc nhiều Khoa, chỉ Admin cấp cao được khóa.

### SCN-06 Sinh viên học môn ngoài Ngành

- **Cho trước:** Sinh viên Ngành A, đợt của A đang mở; môn B có phạm vi Toàn Trường hoặc phạm vi chứa A.
- **Khi:** Sinh viên đăng ký lớp của môn B và các luật khác đều đạt.
- **Thì:** Không từ chối chỉ vì tên Ngành của môn khác; nếu phạm vi môn chỉ chứa B thì từ chối.

### SCN-07 Đạt tiên quyết theo kỳ

- **Cho trước:** Y cần X và Z; L2 chỉ cung cấp bản ghi Đạt X từ kỳ trước.
- **Khi:** Sinh viên đăng ký Y.
- **Thì:** Từ chối vì chưa có Đạt Z. Bản ghi Đạt trong cùng kỳ đăng ký không được coi là có trước.

### SCN-08 Cùng môn, nhiều lớp trùng lịch

- **Cho trước:** Danh sách có hai lớp cùng môn và lịch của chúng trùng nhau.
- **Khi:** Sinh viên chưa chọn lớp nào xem lịch.
- **Thì:** Cả hai vẫn có thể được xem; chỉ lựa chọn thứ hai của cùng Sinh viên bị chặn theo luật một lớp/môn hoặc trùng lịch.

### SCN-09 Lịch sử cuối kỳ

- **Cho trước:** Sinh viên đăng ký A, hủy A, rồi đăng ký B và còn giữ B khi học kỳ kết thúc.
- **Khi:** Sinh viên xem lịch sử.
- **Thì:** Sau khi Admin đóng học kỳ, lịch sử xuất hiện với B; A và chuỗi thao tác hủy không xuất hiện. Nếu lúc đóng kỳ không còn lớp hiệu lực, học kỳ không có mục lịch sử.

### SCN-10 Phí theo năm Khóa

- **Cho trước:** K25, niên khóa 2025–2026, môn 3 tín chỉ và đơn giá 500.000 VND/tín chỉ.
- **Khi:** Sinh viên xem khoản dự kiến.
- **Thì:** Dùng hệ số 1,1 cho năm 1; cùng K25 ở 2026–2027 dùng hệ số 1,2. Không hiển thị tổng học phí học kỳ và không chặn đăng ký do công nợ.

### SCN-11 Dữ liệu thiếu trước khi mở

- **Cho trước:** Niên khóa chưa có đơn giá tín chỉ hoặc môn thiếu phạm vi được phép.
- **Khi:** Admin tạo đợt cho niên khóa đó.
- **Thì:** Không mở đợt; không suy diễn thiếu phạm vi là Toàn Trường.

### SCN-12 Tài khoản bị khóa

- **Cho trước:** Sinh viên đã có ghi danh và tài khoản bị Admin khóa.
- **Khi:** Sinh viên đăng nhập, xem, đăng ký hoặc hủy.
- **Thì:** Chặn mọi thao tác Sinh viên; ghi danh giữ nguyên, vẫn chiếm chỗ; Admin không thay đổi ghi danh đó.

### SCN-13 QR cũ sau khi đổi đăng ký

- **Cho trước:** Sinh viên đã xuất phiếu QR khi đang đăng ký lớp A, sau đó hủy A và đăng ký B thành công.
- **Khi:** Bên ngoài trường quét QR trên phiếu cũ.
- **Thì:** Không cần đăng nhập; QR cũ chỉ hiện thông báo phiếu không còn hiệu lực và không tiết lộ dữ liệu; QR mới nhất xác minh danh sách hiện hành có B, không có A và không có học phí.

### SCN-14 QR giả và không có quyền tìm theo MSSV

- **Cho trước:** Người xác minh không có tài khoản, chỉ biết MSSV của một Sinh viên hoặc có một QR giả.
- **Khi:** Người đó gọi chức năng tra cứu.
- **Thì:** Không thể tra cứu bằng MSSV; QR giả không trả họ tên, MSSV, lớp hay lịch học.

### SCN-15 Đăng ký bị từ chối trên frontend

- **Cho trước:** Lớp đã đầy hoặc một điều kiện đăng ký không đạt.
- **Khi:** Sinh viên gửi đăng ký từ frontend.
- **Thì:** Đăng ký không được ghi nhận; giao diện nêu lý do dễ hiểu bằng tiếng Việt và không báo thành công.

### SCN-16 Bên ngoài xác minh QR trên điện thoại

- **Cho trước:** Bên xác minh dùng điện thoại và có QR hợp lệ.
- **Khi:** Quét QR để mở màn hình xác minh.
- **Thì:** Không cần đăng nhập; thông tin định danh, lớp/lịch hiện hành và thời điểm tra cứu đọc được ở viewport tối thiểu 360 CSS px; học phí không xuất hiện.

### SCN-17 Thao tác không đổi danh sách không thu hồi QR

- **Cho trước:** Sinh viên có QR đang hiệu lực và danh sách ghi danh hiện hành không đổi.
- **Khi:** Yêu cầu thêm/hủy bị từ chối hoặc Sinh viên gửi lại thao tác đã thành công mà không tạo thay đổi mới.
- **Thì:** QR hiện hành vẫn xác minh được và danh sách trả về không đổi.

### SCN-18 Vượt hạn mức tín chỉ chung

- **Cho trước:** Sinh viên đang có 19 tín chỉ ghi danh hiện hành trong học kỳ, lớp muốn đăng ký có 2 tín chỉ và các điều kiện khác đều hợp lệ.
- **Khi:** Sinh viên gửi đăng ký.
- **Thì:** Yêu cầu bị từ chối, tổng ghi danh vẫn là 19 tín chỉ; giao diện nêu lý do vượt mức tối đa 20 và chỉ hiển thị tổng đang đăng ký, không diễn giải thành tín chỉ còn phải học để tốt nghiệp.

## 8. Dự báo thay đổi trong 2 năm

- FUT-01 [Giả định] Nếu CourseReg được dùng thật, có thể cần đồng bộ/nhận dữ liệu L2 thường xuyên thay cho bộ dữ liệu chuẩn bị trước. Rủi ro nếu sai: effort và yêu cầu lỗi/mất kết nối có thể tăng đáng kể.
- FUT-02 [Giả định] Trường có thể thay đổi đơn giá, hệ số hoặc cách tính phí theo niên khóa/đối tượng. Rủi ro nếu công thức hiện tại bị coi là bất biến, thay đổi sau này sẽ cần sửa yêu cầu và kiểm tra lại khoản dự kiến.
- FUT-03 [Giả định] Trường có thể yêu cầu thanh toán, trạng thái nợ phí, thay đổi mức trần 20 tín chỉ hoặc thêm hạn mức theo nhóm, hàng chờ hoặc ngoại lệ học vụ. Các nội dung mở rộng này không nằm trong baseline hiện tại.
- FUT-04 [Giả định] Trong 2 năm có thể cần điều chỉnh chính sách thời hạn, thêm thu hồi thủ công hoặc giới hạn người xem của phiếu/QR nếu chính sách bảo vệ dữ liệu thay đổi. Rủi ro nếu sai: dữ liệu học tập được chia sẻ lâu hơn hoặc rộng hơn chủ đích.
- FUT-05 [Giả định] Có thể cần nhiều nguồn đăng nhập/quản trị hơn hai cấp Admin hiện tại; rủi ro là phạm vi quyền và kiểm toán cần mở rộng.

## 9. Giả định và rủi ro

| ID | Giả định | Rủi ro nếu sai |
|---|---|---|
| ASM-02 [Giả định] | Tài khoản Admin cấp cao/Admin Khoa và phạm vi Khoa được cấp sẵn; CourseReg không có màn hình quản trị danh sách Admin. | Nếu nhà trường cần tự thêm/thu hồi Admin hoặc đổi Khoa được giao, cần yêu cầu quản trị tài khoản riêng. |
| ASM-04 [Giả định] | Mã Khóa có thể liên kết rõ với năm nhập học, ví dụ K25 tương ứng năm 2025; CourseReg nhận được năm nhập học rõ ràng hoặc quy tắc ánh xạ tin cậy. | Nếu mã Khóa không suy ra được năm nhập học, hệ số phí không thể tính chính xác. |
| ASM-05 [Giả định] | Giá được hiển thị bằng VND và làm tròn tới đồng gần nhất. | Nếu trường dùng đơn vị/luật làm tròn khác, số tiền dự kiến phải đổi. |
| ASM-07 | Khi một lớp lỗi, thao tác được xác nhận là khóa lớp; không sửa dữ liệu gốc hoặc tự gỡ ghi danh. | Nếu trường muốn chuyển Sinh viên hàng loạt sang lớp khác hoặc buộc hủy, cần quyền và quy trình riêng. |
| ASM-08 | Tài liệu không quy định định dạng vật lý của dữ liệu L2; Developer Specification phải định nghĩa ánh xạ mà không thay đổi ý nghĩa nghiệp vụ ở REQ-DATA-01 đến REQ-DATA-06. | Nếu đổi định dạng làm mất phạm vi môn, lịch nhiều buổi hoặc học kỳ kết quả, luật đăng ký có thể sai. |
| ASM-09 [Giả định] | Thời điểm trong đợt dùng múi giờ Asia/Ho_Chi_Minh và khoảng nửa mở [StartAt, EndAt). | Nếu đơn vị vận hành hiểu thời điểm biên hoặc múi giờ khác, quyền thao tác ngay đầu/cuối đợt có thể khác mong muốn. |
| ASM-10 | Kết quả lịch sử cuối học kỳ được chốt khi Admin đóng học kỳ; trước đó, Sinh viên xem ghi danh hiện hành của học kỳ như trạng thái đang đăng ký. | Nếu trường cần chốt lịch sử vào thời điểm khác với lúc đóng học kỳ, thời điểm kết xuất cần được đổi trong yêu cầu. |
| ASM-11 [Giả định] | Hai buổi cùng thứ mà một buổi bắt đầu đúng khi buổi kia kết thúc không được coi là xung đột; không yêu cầu khoảng đệm di chuyển giữa lớp. | Nếu trường quy định thời gian nghỉ/di chuyển tối thiểu, CourseReg có thể cho phép lịch không khả thi về mặt di chuyển. |
| ASM-12 [Giả định] | Phiếu được xuất dưới dạng PDF có thể tải xuống và in. | Nếu yêu cầu định dạng khác, cần đổi cách xuất, lưu hoặc in phiếu. |
| ASM-17 [Giả định] | Chưa có bộ nhận diện, wireframe hoặc tiêu chuẩn accessibility riêng; thiết kế dùng phong cách trung tính, điều hướng và nhãn tiếng Việt rõ, các thao tác chính dùng được bằng bàn phím. | Nếu trường có bộ nhận diện hoặc tiêu chuẩn accessibility bắt buộc, cần chỉnh giao diện và kiểm thử trước nghiệm thu. |
| ASM-18 [Giả định] | Mốc 360 CSS px ở NFR-12 là bề rộng nhỏ nhất tạm thời để kiểm tra giao diện điện thoại. | Nếu cần hỗ trợ thiết bị hẹp hơn hoặc yêu cầu accessibility khác, phải cập nhật mốc và kiểm thử phù hợp. |
| ASM-20 [Giả định] | Chưa có ngân sách hosting, ngày go-live production hoặc SLA production riêng; phạm vi hiện tại là bản demo trong mạng nội bộ/lab. | Nếu thời hạn/ngân sách hoặc go-live production xuất hiện, cần đánh giá lại môi trường, ca vận hành, backup và kiểm thử tải. |
| ASM-21 [Giả định] | Vì demo chỉ dùng dữ liệu giả và chạy trong mạng nội bộ/lab, chưa có yêu cầu pháp lý/quyền riêng tư bổ sung ngoài NFR-10 và NFR-17 được cung cấp. | Nếu đưa dữ liệu thật hoặc mở cho người dùng ngoài lab, cần rà soát nghĩa vụ pháp lý, quyền riêng tư và thời hạn lưu/xóa trước khi triển khai. |

## 10. Câu hỏi còn mở

- CLOSE-01 Quy tắc xác minh QR, thời hạn hiệu lực kết hợp thu hồi theo version sau thay đổi danh sách, mạng demo, dữ liệu cũ, tải, khôi phục và kiểm chứng bảo mật đã được chốt; không còn câu hỏi nghiệp vụ cần Chủ dự án trả lời trước khi Architect tiếp tục. Các giả định còn lại và rủi ro của chúng được liệt kê theo ID ở mục 9; chi tiết giao diện/định dạng L2 thuộc wireframe hoặc Developer Specification.

### Truy vết nguồn

- TRACE-01 Yêu cầu tối thiểu của đề bài ban đầu của dự án được ghi ở SRC-01 và REQ-QR-01; các luật trùng lịch, sĩ số và tiên quyết nằm trong REQ-PREREQ-01, REQ-REG-02 và REQ-CAP-01.
- TRACE-02 Quyết định Chủ dự án được gắn SRC-02, SRC-05..SRC-21 và truy vết trực tiếp tới CTX, SCOPE, ROLE, REQ, NFR và SCN trong tài liệu này; không phụ thuộc vào bản nháp BA khác.
- TRACE-03 Các kịch bản SCN và tiêu chí AC là cách kiểm chứng của BA, không tự thêm quyền CRUD, luật học vụ hoặc chức năng tài chính ngoài phạm vi.
