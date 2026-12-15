# Ngày 49 — JavaScript và TypeScript

[← Ngày 48](day-48.md) · [Ngày 50 →](day-50.md)

| # | Từ hoặc cụm từ | IPA (Anh–Mỹ) | Nghĩa tiếng Việt | Ví dụ tiếng Anh và bản dịch |
| ---: | --- | --- | --- | --- |
| 1 | **callback** | /ˈkɔlˌbæk/ | hàm được truyền để gọi lại | The callback runs when the timer finishes.<br> *Hàm gọi lại chạy khi bộ hẹn giờ kết thúc.* |
| 2 | **closure** | /ˈkloʊʒɚ/ | hàm giữ quyền truy cập vào biến ở phạm vi bao quanh | The closure remembers the counter variable.<br> *Hàm closure giữ quyền truy cập vào biến đếm.* |
| 3 | **promise** | /ˈpɹɑməs/ | đối tượng biểu diễn kết quả thực thi bất đồng bộ | The function returns a promise.<br> *Hàm trả về một promise.* |
| 4 | **resolve a promise** | /ɹiˈzɑlv ə ˈpɹɑməs/ | hoàn tất một promise với giá trị thành công | The code resolves the promise with the response data.<br> *Đoạn mã hoàn tất promise bằng dữ liệu phản hồi.* |
| 5 | **reject a promise** | /ɹɪˈdʒɛkt ə ˈpɹɑməs/ | kết thúc promise ở trạng thái thất bại | We reject the promise when the request fails.<br> *Chúng tôi đưa promise vào trạng thái thất bại khi yêu cầu lỗi.* |
| 6 | **asynchronous** | /eɪˈsɪŋkɹənəs/ | bất đồng bộ | Reading the file is asynchronous.<br> *Thao tác đọc tệp diễn ra bất đồng bộ.* |
| 7 | **synchronous** | /ˈsɪŋkɹənəs/ | đồng bộ | This synchronous call blocks until it finishes.<br> *Lời gọi đồng bộ này chặn cho đến khi hoàn thành.* |
| 8 | **event loop** | /ɪˈvɛnt lup/ | vòng lặp sự kiện | The event loop schedules the next task.<br> *Vòng lặp sự kiện điều phối tác vụ tiếp theo.* |
| 9 | **call stack** | /kɔl stæk/ | ngăn xếp lời gọi hàm | The debugger shows the call stack.<br> *Trình gỡ lỗi hiển thị ngăn xếp lời gọi hàm.* |
| 10 | **destructuring** | /diˈstɹʌktʃɚɪŋ/ | phép tách giá trị từ mảng hoặc đối tượng | We use destructuring to read two properties.<br> *Chúng tôi dùng destructuring để lấy hai thuộc tính.* |
| 11 | **spread syntax** | /spɹɛd ˈsɪnˌtæks/ | cú pháp trải phần tử hoặc thuộc tính | Spread syntax copies these items into a new array.<br> *Cú pháp trải đưa các phần tử này vào một mảng mới.* |
| 12 | **template literal** | /ˈtɛmplət ˈlɪtɚəl/ | chuỗi dùng dấu backtick, hỗ trợ nội suy | Use a template literal to insert the name.<br> *Dùng template literal để chèn tên.* |
| 13 | **arrow function** | /ˈæɹoʊ ˈfʌŋkʃən/ | hàm mũi tên | The button uses an arrow function as its handler.<br> *Nút dùng hàm mũi tên để xử lý sự kiện.* |
| 14 | **type annotation** | /taɪp ənəˈteɪʃən/ | chú thích kiểu | Add a type annotation to the parameter.<br> *Thêm chú thích kiểu cho tham số.* |
| 15 | **type inference** | /taɪp ˈɪnfɚəns/ | suy luận kiểu | Type inference gives this variable a number type.<br> *Cơ chế suy luận kiểu xác định biến này có kiểu số.* |
| 16 | **union type** | /ˈjunjən taɪp/ | kiểu hợp | A union type allows a string or a number.<br> *Kiểu hợp cho phép giá trị là chuỗi hoặc số.* |
| 17 | **type narrowing** | /taɪp ˈnɛɹoʊɪŋ/ | thu hẹp kiểu | This check enables type narrowing.<br> *Phép kiểm tra này cho phép thu hẹp kiểu.* |
| 18 | **optional chaining** | /ˈɑpʃənəl ˈtʃeɪnɪŋ/ | truy cập chuỗi thuộc tính có kiểm tra null hoặc undefined | Optional chaining lets us read a nested property safely.<br> *Cú pháp optional chaining cho phép đọc thuộc tính lồng nhau khi đối tượng trung gian có thể vắng mặt.* |
| 19 | **linting** | /ˈlɪntɪŋ/ | kiểm tra mã bằng quy tắc tĩnh | Linting catches unused variables.<br> *Kiểm tra mã tĩnh phát hiện các biến không được dùng.* |
| 20 | **transpile** | /tɹænsˈpaɪl/ | chuyển mã nguồn sang dạng mã nguồn khác | We transpile TypeScript to JavaScript.<br> *Chúng tôi chuyển mã TypeScript sang JavaScript.* |

## Câu mẫu

> The asynchronous function returns a promise that resolves with the response data.
>
> Hàm bất đồng bộ trả về một promise sẽ hoàn tất với dữ liệu phản hồi.

## Thực hành

Mô tả cách một hàm bất đồng bộ trả kết quả và cách bạn khai báo kiểu. Hãy nói hoặc viết 2–3 câu tiếng Anh và dùng ít nhất 3 mục trong bảng.
