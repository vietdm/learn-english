# Ngày 28 — Kiểm thử và gỡ lỗi

[← Ngày 27](day-27.md) · [Ngày 29 →](day-29.md)

| # | Từ hoặc cụm từ | IPA (Anh–Mỹ) | Nghĩa tiếng Việt | Ví dụ tiếng Anh và bản dịch |
| ---: | --- | --- | --- | --- |
| 1 | **bug** | /bʌɡ/ | lỗi phần mềm | This bug affects the search page.<br> *Lỗi này ảnh hưởng đến trang tìm kiếm.* |
| 2 | **reproduce** | /ˌɹipɹəˈdus/ | tái hiện lỗi | I can reproduce the bug on my laptop.<br> *Tôi có thể tái hiện lỗi trên laptop của mình.* |
| 3 | **expected behavior** | /ɪkˈspɛktəd bɪˈheɪvjɚ/ | hành vi mong đợi | The expected behavior is to show an empty list.<br> *Hành vi mong đợi là hiển thị một danh sách trống.* |
| 4 | **actual behavior** | /ˈæktʃəwəl bɪˈheɪvjɚ/ | hành vi thực tế | The actual behavior is a blank page.<br> *Thực tế là trang chỉ hiện màu trắng.* |
| 5 | **edge case** | /ɛdʒ keɪs/ | trường hợp biên hoặc ở điều kiện cực hạn | An empty input is an edge case for this function.<br> *Đầu vào trống là một trường hợp biên của hàm này.* |
| 6 | **test case** | /tɛst keɪs/ | ca kiểm thử | This test case covers an invalid email address.<br> *Ca kiểm thử này kiểm tra trường hợp địa chỉ email không hợp lệ.* |
| 7 | **unit test** | /ˈjunət tɛst/ | kiểm thử đơn vị | Write a unit test for the parser.<br> *Viết một bài kiểm thử đơn vị cho bộ phân tích cú pháp.* |
| 8 | **integration test** | /ˌɪntəˈɡɹeɪʃən tɛst/ | kiểm thử tích hợp | The integration test checks the API and database together.<br> *Bài kiểm thử tích hợp kiểm tra API và cơ sở dữ liệu cùng nhau.* |
| 9 | **end-to-end test** | /ˌɛnd tə ˈɛnd tɛst/ | kiểm thử đầu cuối | The end-to-end test covers the full checkout process.<br> *Bài kiểm thử đầu cuối bao quát toàn bộ quy trình thanh toán.* |
| 10 | **regression test** | /ɹəˈɡɹɛʃən tɛst/ | kiểm thử hồi quy | I added a regression test for the bug.<br> *Tôi thêm bài kiểm thử hồi quy cho lỗi này.* |
| 11 | **assertion** | /əˈsɝʃən/ | mệnh đề kiểm tra điều kiện mong đợi trong mã hoặc bài test | The assertion checks the length of the list.<br> *Mệnh đề kiểm tra đối chiếu độ dài của danh sách.* |
| 12 | **mock** | /mɑk/ | đối tượng hoặc hành vi giả lập trong kiểm thử | We use a mock for the payment service.<br> *Chúng tôi dùng một đối tượng giả lập cho dịch vụ thanh toán.* |
| 13 | **fixture** | /ˈfɪkstʃɚ/ | dữ liệu hoặc thiết lập chuẩn bị sẵn cho bài test | The fixture provides three sample users.<br> *Dữ liệu kiểm thử có sẵn cung cấp ba người dùng mẫu.* |
| 14 | **stack trace** | /stæk tɹeɪs/ | dấu vết chuỗi lời gọi hàm khi xảy ra lỗi | The stack trace points to the parser.<br> *Dấu vết chuỗi lời gọi hàm chỉ về bộ phân tích cú pháp.* |
| 15 | **step into** | /stɛp ɪnˈtu/ | chạy từng bước và đi vào bên trong hàm được gọi khi gỡ lỗi | Step into the function to see what it does.<br> *Khi gỡ lỗi, hãy đi vào hàm để xem nó làm gì.* |
| 16 | **debugger** | /ˌdiˈbʌɡɚ/ | trình gỡ lỗi | Run the app with the debugger attached.<br> *Chạy ứng dụng với trình gỡ lỗi được kết nối.* |
| 17 | **log level** | /lɑɡ ˈlɛvəl/ | mức độ của bản ghi, ví dụ WARN hoặc ERROR | Set the log level to WARN.<br> *Đặt mức ghi log thành WARN.* |
| 18 | **root cause** | /ɹut kɑz/ | nguyên nhân gốc | We found the root cause of the failure.<br> *Chúng tôi đã tìm ra nguyên nhân gốc của sự cố.* |
| 19 | **patch** | /pætʃ/ | bản vá | The patch is ready to test.<br> *Bản vá đã sẵn sàng để kiểm thử.* |
| 20 | **test coverage** | /tɛst ˈkʌvɚədʒ/ | độ bao phủ kiểm thử | The new tests improved test coverage.<br> *Các bài kiểm thử mới tăng độ bao phủ kiểm thử.* |

## Câu mẫu

> I reproduced the bug and added a regression test.
>
> Tôi đã tái hiện lỗi và bổ sung một bài kiểm thử hồi quy.

## Thực hành

Mô tả một lỗi và cách bạn kiểm tra bản sửa. Hãy nói hoặc viết 2–3 câu tiếng Anh và dùng ít nhất 3 mục trong bảng.

> Describe a bug and how you verified the fix.
