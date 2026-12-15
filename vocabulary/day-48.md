# Ngày 48 — Java và hệ sinh thái JVM

[← Ngày 47](day-47.md) · [Ngày 49 →](day-49.md)

| # | Từ hoặc cụm từ | IPA (Anh–Mỹ) | Nghĩa tiếng Việt | Ví dụ tiếng Anh và bản dịch |
| ---: | --- | --- | --- | --- |
| 1 | **class** | /klæs/ | lớp | This class parses configuration files.<br> *Lớp này phân tích các tệp cấu hình.* |
| 2 | **instance** | /ˈɪnstəns/ | thể hiện của một lớp | Create an instance of the service class.<br> *Tạo một thể hiện của lớp dịch vụ.* |
| 3 | **constructor** | /kənˈstɹʌktɚ/ | hàm khởi tạo | The constructor takes two arguments.<br> *Hàm khởi tạo nhận hai đối số.* |
| 4 | **interface** | /ˈɪntɚˌfeɪs/ | giao diện định nghĩa hợp đồng trong mã | The class implements this interface.<br> *Lớp này triển khai giao diện đó.* |
| 5 | **implementation** | /ˌɪmpləmənˈteɪʃən/ | phần hiện thực | We changed the implementation of the parser.<br> *Chúng tôi thay đổi phần hiện thực của bộ phân tích.* |
| 6 | **inheritance** | /ɪnˈhɛɹətəns/ | kế thừa | The example uses inheritance to reuse behavior.<br> *Ví dụ dùng kế thừa để tái sử dụng hành vi.* |
| 7 | **override** | /ˌoʊvɚˈɹaɪd/ | ghi đè phương thức của lớp cha | You can override this method in a subclass.<br> *Bạn có thể ghi đè phương thức này trong lớp con.* |
| 8 | **overload** | /ˌoʊvɚˈloʊd/ | nạp chồng phương thức | We overload the method to accept a file path.<br> *Chúng tôi nạp chồng phương thức để nhận đường dẫn tệp.* |
| 9 | **exception** | /ɪkˈsɛpʃən/ | ngoại lệ | The parser throws an exception on invalid input.<br> *Bộ phân tích ném ngoại lệ khi đầu vào không hợp lệ.* |
| 10 | **checked exception** | /tʃɛkt ɪkˈsɛpʃən/ | ngoại lệ phải được xử lý hoặc khai báo | This method declares a checked exception.<br> *Phương thức này khai báo một ngoại lệ được kiểm tra.* |
| 11 | **unchecked exception** | /ənˈtʃɛkt ɪkˈsɛpʃən/ | ngoại lệ không buộc xử lý hoặc khai báo | An unchecked exception can propagate without a throws declaration.<br> *Ngoại lệ không được kiểm tra có thể lan ra mà không cần khai báo throws.* |
| 12 | **catch block** | /kætʃ blɑk/ | khối bắt ngoại lệ | The catch block logs the error.<br> *Khối bắt ngoại lệ ghi lại lỗi.* |
| 13 | **generic type** | /dʒəˈnɛɹɪk taɪp/ | kiểu dữ liệu có tham số kiểu | This list uses a generic type.<br> *Danh sách này dùng kiểu có tham số kiểu.* |
| 14 | **type parameter** | /taɪp pɚˈæmətɚ/ | tham số kiểu | The type parameter is named T.<br> *Tham số kiểu có tên T.* |
| 15 | **immutable** | /ɪˈmjutəbəl/ | bất biến | The configuration object is immutable.<br> *Đối tượng cấu hình là bất biến.* |
| 16 | **garbage collection** | /ˈɡɑɹbɪdʒ kəˈlɛkʃən/ | thu gom bộ nhớ tự động | Garbage collection frees memory from unreachable objects.<br> *Cơ chế thu gom giải phóng bộ nhớ của đối tượng không còn truy cập được.* |
| 17 | **heap** | /hip/ | vùng nhớ heap | The objects are allocated on the heap.<br> *Các đối tượng được cấp phát trong vùng nhớ heap.* |
| 18 | **bytecode** | /ˈbaɪtˌkoʊd/ | mã trung gian dạng bytecode | The compiler translates Java into bytecode.<br> *Trình biên dịch chuyển Java thành bytecode.* |
| 19 | **virtual machine** | /ˈvɝtʃuəl məˈʃin/ | máy ảo | The virtual machine executes the bytecode.<br> *Máy ảo thực thi bytecode.* |
| 20 | **classpath** | /ˈklæsˌpæθ/ | tập đường dẫn tìm lớp và tài nguyên Java | The library is missing from the classpath.<br> *Thư viện chưa có trong classpath.* |

## Câu mẫu

> The class implements an interface and throws an exception when the input is invalid.
>
> Lớp triển khai một giao diện và ném ngoại lệ khi đầu vào không hợp lệ.

## Thực hành

Giải thích một đoạn Java dùng interface và cách xử lý ngoại lệ. Hãy nói hoặc viết 2–3 câu tiếng Anh và dùng ít nhất 3 mục trong bảng.
