# Ngày 51 — Thiết kế API và xử lý lỗi

[← Ngày 50](day-50.md) · [Ngày 52 →](day-52.md)

| # | Từ hoặc cụm từ | IPA (Anh–Mỹ) | Nghĩa tiếng Việt | Ví dụ tiếng Anh và bản dịch |
| ---: | --- | --- | --- | --- |
| 1 | **resource** | /ˈɹisɔɹs/ | tài nguyên được API biểu diễn | Each order is a resource.<br> *Mỗi đơn hàng là một tài nguyên.* |
| 2 | **resource identifier** | /ˈɹisɔɹs aɪˈdɛntəˌfaɪɚ/ | mã định danh tài nguyên | The resource identifier is part of the URL.<br> *Mã định danh tài nguyên là một phần của URL.* |
| 3 | **path parameter** | /pæθ pɚˈæmətɚ/ | tham số nằm trong đường dẫn | The path parameter contains the order ID.<br> *Tham số đường dẫn chứa mã đơn hàng.* |
| 4 | **request body** | /ɹɪˈkwɛst ˈbɑdi/ | phần thân yêu cầu | The request body must contain a name.<br> *Phần thân yêu cầu phải chứa tên.* |
| 5 | **response body** | /ɹɪˈspɑns ˈbɑdi/ | phần thân phản hồi | The response body contains the error details.<br> *Phần thân phản hồi chứa chi tiết lỗi.* |
| 6 | **content type** | /ˈkɑntɛnt taɪp/ | loại nội dung của dữ liệu hoặc thông điệp | Check the content type before parsing the body.<br> *Kiểm tra loại nội dung trước khi phân tích phần thân.* |
| 7 | **contract** | /ˈkɑnˌtɹækt/ | hợp đồng quy định hành vi và cấu trúc dữ liệu | The test checks the API contract.<br> *Bài kiểm thử kiểm tra hợp đồng API.* |
| 8 | **versioning** | /ˈvɝʒənɪŋ/ | việc quản lý phiên bản | Versioning lets us support older clients.<br> *Quản lý phiên bản giúp chúng tôi hỗ trợ ứng dụng khách cũ.* |
| 9 | **backward compatibility** | /ˈbækwɚd kəmˌpætəˈbɪləti/ | khả năng tương thích ngược | The new field preserves backward compatibility.<br> *Trường mới duy trì khả năng tương thích ngược.* |
| 10 | **breaking change** | /ˈbɹeɪkɪŋ tʃeɪndʒ/ | thay đổi làm mất tương thích | Removing that field is a breaking change.<br> *Xóa trường đó là thay đổi làm mất tương thích.* |
| 11 | **deprecate** | /dɪpɹəˈkeɪt/ | đánh dấu không khuyến nghị dùng và có thể bỏ sau | We plan to deprecate the old route.<br> *Chúng tôi định đánh dấu tuyến cũ là không còn được khuyến nghị.* |
| 12 | **idempotent** | /ˌaɪdəmˈpoʊtənt/ | lặp lại vẫn cho cùng hiệu ứng dự kiến | Deleting the same resource twice is idempotent in this API.<br> *Xóa cùng một tài nguyên hai lần có cùng hiệu ứng dự kiến trong API này.* |
| 13 | **retry** | /ɹiˈtɹaɪ/ | thử lại | The client will retry after one second.<br> *Ứng dụng khách sẽ thử lại sau một giây.* |
| 14 | **retry policy** | /ɹiˈtɹaɪ ˈpɑləsi/ | quy tắc thử lại | The retry policy allows three attempts.<br> *Quy tắc thử lại cho phép ba lần thử.* |
| 15 | **exponential backoff** | /ˌɛkspəˈnɛnʃəl ˈbæˌkɔf/ | tăng thời gian chờ theo cấp số nhân | The client uses exponential backoff between retries.<br> *Ứng dụng khách tăng thời gian chờ theo cấp số nhân giữa các lần thử lại.* |
| 16 | **validation error** | /ˌvæləˈdeɪʃən ˈɛɹɚ/ | lỗi do dữ liệu không hợp lệ | An invalid email triggers a validation error.<br> *Email không hợp lệ gây ra lỗi kiểm tra tính hợp lệ.* |
| 17 | **error code** | /ˈɛɹɚ koʊd/ | mã lỗi | Use the error code to identify the failure.<br> *Dùng mã lỗi để xác định lỗi.* |
| 18 | **error message** | /ˈɛɹɚ ˈmɛsədʒ/ | thông báo lỗi | The error message explains which field is missing.<br> *Thông báo lỗi giải thích trường nào còn thiếu.* |
| 19 | **fallback** | /ˈfɔlˌbæk/ | phương án dự phòng | Use a cached response as a fallback.<br> *Dùng phản hồi đã lưu đệm làm phương án dự phòng.* |
| 20 | **upstream service** | /ˈʌpˌstɹim ˈsɝvəs/ | dịch vụ phụ thuộc mà hệ thống gọi đến | The upstream service returned an error.<br> *Dịch vụ phụ thuộc trả về lỗi.* |

## Câu mẫu

> The request body failed validation, and the response body contained an error code.
>
> Phần thân yêu cầu không hợp lệ, và phần thân phản hồi chứa mã lỗi.

## Thực hành

Giải thích cách thiết kế một API để ứng dụng khách có thể xử lý lỗi và thử lại. Hãy nói hoặc viết 2–3 câu tiếng Anh và dùng ít nhất 3 mục trong bảng.
