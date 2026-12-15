# Ngày 25 — Backend và API

[← Ngày 24](day-24.md) · [Ngày 26 →](day-26.md)

| # | Từ hoặc cụm từ | IPA (Anh–Mỹ) | Nghĩa tiếng Việt | Ví dụ tiếng Anh và bản dịch |
| ---: | --- | --- | --- | --- |
| 1 | **client** | /ˈklaɪənt/ | ứng dụng hoặc thiết bị gửi yêu cầu | The client sends a request to the API.<br> *Ứng dụng khách gửi yêu cầu đến API.* |
| 2 | **server-side** | /ˈsɝvɚˌsaɪd/ | ở phía máy chủ | Run the validation on the server side.<br> *Thực hiện kiểm tra tính hợp lệ ở phía máy chủ.* |
| 3 | **backend** | /ˈbækˌɛnd/ | phần xử lý phía máy chủ | The backend processes the payment.<br> *Backend xử lý khoản thanh toán.* |
| 4 | **endpoint** | /ˈɛndˌpɔɪnt/ | điểm truy cập của API | This endpoint returns a list of orders.<br> *Điểm truy cập API này trả về danh sách đơn hàng.* |
| 5 | **request** | /ɹɪˈkwɛst/ | yêu cầu gửi đến hệ thống | The browser sends a request when the page opens.<br> *Trình duyệt gửi yêu cầu khi trang mở.* |
| 6 | **response** | /ɹɪˈspɑns/ | phản hồi | The response includes the new order ID.<br> *Phản hồi chứa mã đơn hàng mới.* |
| 7 | **HTTP method** | /ˌeɪtʃ ti ti ˈpi ˈmɛθəd/ | phương thức HTTP, như GET hoặc POST | Use the GET HTTP method to read this resource.<br> *Dùng phương thức HTTP GET để đọc tài nguyên này.* |
| 8 | **status code** | /ˈstætəs koʊd/ | mã trạng thái | The API returned status code 404.<br> *API trả về mã trạng thái 404.* |
| 9 | **header** | /ˈhɛdɚ/ | trường thông tin đi kèm yêu cầu hoặc phản hồi | Check the Content-Type header.<br> *Hãy kiểm tra trường tiêu đề Content-Type.* |
| 10 | **payload** | /ˈpeɪˌloʊd/ | dữ liệu được gửi trong thông điệp | The payload contains the order details.<br> *Dữ liệu gửi đi chứa thông tin chi tiết đơn hàng.* |
| 11 | **query parameter** | /ˈkwiɹi pɚˈæmətɚ/ | tham số truy vấn trong URL | Use a query parameter to select the page.<br> *Dùng tham số truy vấn để chọn trang.* |
| 12 | **middleware** | /ˈmɪdəlˌwɛɹ/ | lớp xử lý trung gian | This middleware logs incoming requests.<br> *Lớp trung gian này ghi log các yêu cầu đến.* |
| 13 | **authentication** | /ɔˌθɛntəˈkeɪʃən/ | xác thực danh tính | Authentication is required to access your account.<br> *Bạn cần xác thực danh tính để truy cập tài khoản.* |
| 14 | **authorization** | /ˌɔθəɹəˈzeɪʃən/ | kiểm tra hoặc cấp quyền thực hiện thao tác | Authorization determines whether the user can edit the order.<br> *Kiểm tra quyền xác định người dùng có được sửa đơn hàng hay không.* |
| 15 | **token** | /ˈtoʊkən/ | chuỗi dùng đại diện thông tin xác thực hoặc quyền truy cập, tùy cơ chế | The access token expires in an hour.<br> *Token truy cập hết hạn sau một giờ.* |
| 16 | **validate** | /ˈvælədeɪt/ | kiểm tra tính hợp lệ | Validate the input before saving it.<br> *Kiểm tra tính hợp lệ của dữ liệu nhập trước khi lưu.* |
| 17 | **serialize** | /ˈsɪɹiəˌlaɪz/ | chuyển dữ liệu sang định dạng để truyền hoặc lưu | Serialize the object as JSON.<br> *Chuyển đối tượng sang định dạng JSON.* |
| 18 | **pagination** | /ˌpædʒəˈneɪʃən/ | phân trang | Add pagination to the results page.<br> *Thêm phân trang cho trang kết quả.* |
| 19 | **rate limit** | /ɹeɪt ˈlɪmət/ | giới hạn số yêu cầu theo thời gian | The client reached the rate limit.<br> *Ứng dụng khách đã chạm giới hạn số yêu cầu.* |
| 20 | **webhook** | /ˈwɛbˌhʊk/ | cơ chế gửi thông báo HTTP khi sự kiện xảy ra | The service sends a webhook when an order ships.<br> *Dịch vụ gửi thông báo qua webhook khi đơn hàng được gửi đi.* |

## Câu mẫu

> The endpoint validates the payload before sending a response.
>
> Điểm truy cập API kiểm tra dữ liệu gửi lên trước khi trả về phản hồi.

## Thực hành

Mô tả điều gì xảy ra khi ứng dụng khách gửi yêu cầu API. Hãy nói hoặc viết 2–3 câu tiếng Anh và dùng ít nhất 3 mục trong bảng.

> Describe what happens when a client sends an API request.
