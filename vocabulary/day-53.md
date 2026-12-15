# Ngày 53 — Dữ liệu, bộ nhớ đệm và hàng đợi

[← Ngày 52](day-52.md) · [Ngày 54 →](day-54.md)

| # | Từ hoặc cụm từ | IPA (Anh–Mỹ) | Nghĩa tiếng Việt | Ví dụ tiếng Anh và bản dịch |
| ---: | --- | --- | --- | --- |
| 1 | **cache** | /kæʃ/ | bộ nhớ đệm | The app reads the result from the cache.<br> *Ứng dụng đọc kết quả từ bộ nhớ đệm.* |
| 2 | **cache key** | /kæʃ ki/ | khóa dùng để truy cập mục lưu đệm | The user ID is part of the cache key.<br> *Mã người dùng là một phần của khóa bộ nhớ đệm.* |
| 3 | **cache hit** | /kæʃ hɪt/ | lần tìm thấy dữ liệu trong bộ nhớ đệm | A cache hit skips the database query.<br> *Khi tìm thấy dữ liệu trong bộ nhớ đệm, ứng dụng bỏ qua truy vấn cơ sở dữ liệu.* |
| 4 | **cache miss** | /kæʃ mɪs/ | lần không tìm thấy dữ liệu lưu đệm | A cache miss triggers a database query.<br> *Thiếu dữ liệu trong bộ nhớ đệm sẽ dẫn đến truy vấn cơ sở dữ liệu.* |
| 5 | **expiration** | /ˌɛkspəˈɹeɪʃən/ | việc hết hạn | Set an expiration on each cache entry.<br> *Đặt thời hạn cho từng mục trong bộ nhớ đệm.* |
| 6 | **time to live** | /taɪm tə laɪv/ | thời gian tồn tại trước khi mục hết hiệu lực | The cache entry has a time to live of one minute.<br> *Mục lưu đệm có thời gian tồn tại một phút.* |
| 7 | **invalidate** | /ɪnˈvælɪˌdeɪt/ | làm mất hiệu lực | Invalidate the cache entry after a write.<br> *Làm mất hiệu lực mục lưu đệm sau khi ghi dữ liệu.* |
| 8 | **eviction** | /ɪˈvɪkʃən/ | việc bộ đệm chủ động loại bỏ mục | We observed more evictions after the traffic spike.<br> *Chúng tôi ghi nhận nhiều mục bị loại hơn sau khi lưu lượng tăng đột biến.* |
| 9 | **stale data** | /steɪl ˈdeɪtə/ | dữ liệu đã cũ | The dashboard briefly showed stale data.<br> *Bảng điều khiển hiển thị dữ liệu cũ trong chốc lát.* |
| 10 | **queue** | /kju/ | hàng đợi | Put the job on the queue.<br> *Đưa tác vụ vào hàng đợi.* |
| 11 | **enqueue** | /ɛnˈkju/ | đưa vào hàng đợi | The API enqueues a background job.<br> *API đưa một tác vụ nền vào hàng đợi.* |
| 12 | **dequeue** | /diˈkju/ | lấy ra khỏi hàng đợi | The worker dequeues the next job.<br> *Tiến trình xử lý lấy tác vụ tiếp theo khỏi hàng đợi.* |
| 13 | **message broker** | /ˈmɛsədʒ ˈbɹoʊkɚ/ | dịch vụ trung gian chuyển thông điệp | The message broker routes events to subscribers.<br> *Dịch vụ trung gian chuyển sự kiện đến bên đăng ký nhận.* |
| 14 | **producer** | /pɹəˈdusɚ/ | bên tạo hoặc gửi thông điệp | The producer publishes one message per order.<br> *Bên gửi phát một thông điệp cho mỗi đơn hàng.* |
| 15 | **consumer** | /kənˈsumɚ/ | bên nhận và xử lý thông điệp | The consumer reads messages from the queue.<br> *Bên nhận đọc thông điệp từ hàng đợi.* |
| 16 | **acknowledgment** | /ækˈnɑlɪdʒmənt/ | tín hiệu xác nhận đã nhận hoặc xử lý | The worker sends an acknowledgment after processing.<br> *Tiến trình gửi xác nhận sau khi xử lý.* |
| 17 | **dead-letter queue** | /ˈdɛd ˈlɛtɚ kju/ | hàng đợi dành cho thông điệp không xử lý được | Failed messages go to a dead-letter queue.<br> *Thông điệp xử lý thất bại được đưa vào hàng đợi riêng.* |
| 18 | **background job** | /ˈbækˌɡɹaʊnd dʒɑb/ | tác vụ chạy nền | A background job sends the email.<br> *Một tác vụ nền gửi email.* |
| 19 | **batch processing** | /bætʃ ˈpɹɑsɛsɪŋ/ | xử lý theo lô | Batch processing runs every night.<br> *Quy trình xử lý theo lô chạy mỗi đêm.* |
| 20 | **throughput** | /ˈθɹuˌpʊt/ | lượng công việc xử lý được trong một đơn vị thời gian | Adding a worker improved throughput.<br> *Thêm tiến trình xử lý giúp tăng thông lượng.* |

## Câu mẫu

> A cache miss reads from the database and stores the result with a time to live.
>
> Khi bộ đệm không có dữ liệu, hệ thống đọc từ cơ sở dữ liệu rồi lưu kết quả với thời hạn.

## Thực hành

Mô tả cách đặt thời hạn lưu đệm và xử lý yêu cầu nền. Hãy nói hoặc viết 2–3 câu tiếng Anh và dùng ít nhất 3 mục trong bảng.
