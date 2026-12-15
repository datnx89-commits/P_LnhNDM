# Student transactions

Quy ước: **Có** = đã có trước lượt sửa này; **Mới** = nghiệp vụ mới được tính; **Mở rộng** = đã triển khai nhưng không cộng riêng vì dùng cùng nghiệp vụ. Các thao tác mở/đóng popup, chuyển trang, phân trang, chọn đáp án tạm thời và các nút lặp cùng API không được tính.

| STT | Screen | Transaction | FE Processing | BE Processing | API | Status |
| ---: | --- | --- | --- | --- | --- | --- |
| 1 | Dashboard | Xem tổng quan cá nhân | Hiển thị số lượt, điểm, đề lưu | Tổng hợp theo student | `GET /student/dashboard` | Có |
| 2 | Dashboard | Tiếp tục bài dở | Hiển thị tối đa 10 bài, đi vào draft | Lọc `IN_PROGRESS`, ownership, đề công khai | `GET /student/attempts/in-progress`; `GET /student/attempts/{id}/draft` | Mở rộng: cùng nghiệp vụ khôi phục bài |
| 3 | Library | Xem danh sách đề công khai | Hiển thị đề và phân trang | Lọc visibility, moderation | `GET /student/library/exams` | Có |
| 4 | Library | Tìm/lọc đề | Gửi từ khóa, môn, khối | Áp dụng bộ lọc phía server | `GET /student/library/exams` | Có |
| 5 | Library | Xem danh sách bộ đề công khai | Hiển thị bộ đề | Lọc bộ đề công khai | `GET /student/library/collections` | Có |
| 6 | Library | Tìm/lọc bộ đề | Gửi từ khóa, môn, khối | Áp dụng bộ lọc phía server | `GET /student/library/collections` | Có |
| 7 | Library | Lưu đề | Cập nhật trạng thái đề | Kiểm tra đề công khai, chống trùng | `PUT /student/bookmarks/{examId}` | Có |
| 8 | Library | Bỏ lưu đề | Cập nhật trạng thái đề | Xóa bookmark thuộc student | `DELETE /student/bookmarks/{examId}` | Có |
| 9 | Library | Xuất đề PDF sạch | Tải file PDF | Kiểm tra quyền, tạo PDF không đáp án | `POST /student/library/exams/{id}/export-pdf` | Có |
| 10 | Exam Detail | Xem chi tiết đề | Hiển thị câu hỏi, cấu hình đề | Chỉ trả đề công khai, ẩn đáp án theo rule | `GET /student/library/exams/{id}` | Có |
| 11 | Exam Detail | Gửi báo lỗi nội dung/câu hỏi | Gửi mô tả, câu hỏi, loại lỗi | Xác thực câu thuộc đề; BR-16 chống báo cáo chờ trùng | `POST /student/error-reports` | Có |
| 12 | Exam Detail | Gửi báo cáo vi phạm/hệ thống | Gửi mô tả và loại lỗi | Kiểm tra scope, thông báo admin | `POST /student/error-reports` | Có |
| 13 | Collection Detail | Xem đề trong bộ | Hiển thị danh sách đề | Chỉ trả đề công khai trong bộ | `GET /student/library/collections/{id}` | Có |
| 14 | Collection Detail | Tìm đề trong bộ | Lọc tên trong danh sách đã tải | Trả toàn bộ đề hợp lệ của bộ | `GET /student/library/collections/{id}` | Mới |
| 15 | Collection Detail | Lưu nhiều đề | Chọn nhiều đề, báo kết quả từng đề | Kiểm tra quyền và chống trùng cho từng đề | Nhiều `PUT /student/bookmarks/{examId}` | Mở rộng: cùng nghiệp vụ lưu đề; không tính |
| 16 | Exam Attempt | Bắt đầu lượt làm online | Chọn cấu hình, tạo lượt | Kiểm tra đề/câu hỏi, lưu snapshot | `POST /student/attempts` | Có |
| 17 | Exam Attempt | Lưu nháp | Gửi đáp án hiện tại | Kiểm tra ownership, phiên bản đề, lưu đáp án | `PUT /student/attempts/{id}/draft` | Có |
| 18 | Exam Attempt | Khôi phục bài nháp | Tải đáp án và thứ tự câu | Kiểm tra ownership, trạng thái, phiên bản đề | `GET /student/attempts/{id}/draft` | Có |
| 19 | Exam Attempt | Nộp/chấm bài | Gửi đáp án và idempotency key | Chấm điểm, chống nộp trùng, giao dịch | `POST /student/attempts/{id}/submit` | Có |
| 20 | Attempt Result | Xem kết quả chi tiết | Hiển thị bài, đáp án khi được phép | Kiểm tra ownership, answer visibility | `GET /student/attempts/{id}` | Có |
| 21 | Attempt Result | Lọc câu đúng/sai | Lọc kết quả đã tải | Dữ liệu correctness chỉ trả khi được phép | `GET /student/attempts/{id}` | Có |
| 22 | Offline Check | Xem đáp án đề | Hiển thị khóa đáp án | Chỉ trả khi policy cho phép | `GET /student/library/exams/{id}/answer-key` | Có |
| 23 | Offline Check | Đối chiếu đáp án offline | Gửi đáp án, hiển thị kết quả | Chấm điểm, idempotency, lưu lượt offline | `POST /student/library/exams/{id}/offline-check` | Có |
| 24 | History | Xem lịch sử | Hiển thị lượt thuộc student | Ownership, phân trang, ẩn điểm theo policy | `GET /student/attempts` | Có |
| 25 | History | Lọc theo hình thức | Chọn online/offline | Lọc attempt mode | `GET /student/attempts?mode=` | Có |
| 26 | History | Tìm theo tên đề/khoảng ngày | Gửi từ khóa và hai mốc ngày | Lọc server, xác thực khoảng ngày | `GET /student/attempts?q=&from=&to=` | Mới |
| 27 | History | So sánh hai lần làm cùng đề | Chọn hai lượt qua nhiều trang, so câu đúng/điểm và chênh lệch | Trả lượt thuộc student và điểm được phép thấy | `GET /student/attempts` | Mới |
| 28 | History | Xuất lịch sử CSV | Lấy mọi trang theo bộ lọc, tạo CSV | Lọc ownership và visibility trên mỗi trang | `GET /student/attempts` | Mới |
| 29 | Bookmarks | Xem đề đã lưu | Hiển thị danh sách | Lọc theo student và đề còn công khai | `GET /student/bookmarks` | Có |
| 30 | Bookmarks | Tìm đề đã lưu | Gửi từ khóa, reset trang | Tìm theo title, giới hạn độ dài | `GET /student/bookmarks?q=` | Mới |
| 31 | Bookmarks | Bỏ lưu nhiều đề | Chọn nhiều, báo số thành công | Xóa từng bookmark thuộc student | Nhiều `DELETE /student/bookmarks/{examId}` | Mở rộng: cùng nghiệp vụ bỏ lưu; không tính |
| 32 | Statistics | Xem thống kê theo môn | Hiển thị lượt, điểm TB, tỷ lệ đúng | Tổng hợp bài online được chấm | `GET /student/stats/by-subject` | Có |
| 33 | Statistics | Lọc theo khoảng ngày | Gửi hai mốc ngày | Tổng hợp theo `SubmittedAt`, xác thực khoảng | `GET /student/stats/by-subject?from=&to=` | Mới |
| 34 | Statistics | Xem chi tiết môn | Mở số câu đúng/tổng câu từ thống kê | Cùng tập tổng hợp theo môn | `GET /student/stats/by-subject` | Mở rộng: cùng nghiệp vụ thống kê; không tính |
| 35 | Statistics | Xem biến động điểm theo môn | Tải lượt được chấm, hiển thị 20 điểm gần nhất | Lọc student/môn/ngày, ẩn điểm theo policy | `GET /student/attempts?subjectId=&mode=ONLINE` | Mới |
| 36 | Statistics | Xuất thống kê CSV | Xuất toàn bộ môn sau lọc | Cùng tập tổng hợp theo khoảng ngày | `GET /student/stats/by-subject` | Mới |
| 37 | Reports | Xem báo cáo và phản hồi | Hiển thị nội dung, trạng thái, handler note | Chỉ lấy báo cáo do student gửi | `GET /student/error-reports` | Có |
| 38 | Reports | Tìm/lọc báo cáo | Lọc nội dung, đề, trạng thái đã tải | Danh sách thuộc student | `GET /student/error-reports` | Mở rộng: cùng nghiệp vụ tra cứu; không tính |
| 39 | Reports | Thu hồi báo cáo chờ | Gửi yêu cầu, tải lại danh sách | Cập nhật có điều kiện theo reporter và `PENDING` | `DELETE /student/error-reports/{reportId}` | Mới |
| 40 | Attempt Result | Xuất PDF kết quả | Tải PDF của lượt làm | Kiểm tra ownership, answer visibility, tạo PDF từ dữ liệu thật | `GET /student/attempts/{id}/result-pdf` | Mới |
| 41 | Attempt Result | Luyện lại câu trả lời sai | Trả lời lại câu sai, kiểm tra và làm lại tại màn kết quả | Chỉ cung cấp câu/đáp án khi policy cho phép | `GET /student/attempts/{id}`; `GET /student/library/exams/{id}/answer-key` | Mới |

**Tổng tính:** 25 đã có + 11 mới = **36 transaction**. Năm dòng mở rộng (2, 15, 31, 34, 38) không cộng. Chưa đạt 55–60; không chia nhỏ nút bấm để nâng số.

**Kiểm chứng:** Frontend và Backend build thành công; 34 test Student qua. Chưa thử end-to-end với SQL Server thực và tài khoản Student; chưa xác minh constraint trạng thái `WITHDRAWN` trên database dùng chung. Trong checkout không tìm thấy SRS, API Design, PROJECT_STRUCTURE hoặc FEATURE_BASED_GUIDE nên chưa thể đối chiếu BR-12/14 với văn bản gốc. Muốn bổ sung thêm nghiệp vụ để đạt 55–60 cần các tài liệu này để tránh mở rộng sai phạm vi.
