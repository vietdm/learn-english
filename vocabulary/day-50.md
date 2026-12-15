# Ngày 50 — Trình duyệt, sự kiện và thao tác DOM

[← Ngày 49](day-49.md) · [Ngày 51 →](day-51.md)

| # | Từ hoặc cụm từ | IPA (Anh–Mỹ) | Nghĩa tiếng Việt | Ví dụ tiếng Anh và bản dịch |
| ---: | --- | --- | --- | --- |
| 1 | **DOM node** | /dɑm noʊd/ | nút trong mô hình tài liệu DOM | This element is a DOM node.<br> *Phần tử này là một nút DOM.* |
| 2 | **element** | /ˈɛləmənt/ | phần tử HTML hoặc DOM | Select the element by its ID.<br> *Chọn phần tử theo ID.* |
| 3 | **attribute** | /ˈætɹəˌbjut/ | thuộc tính HTML | The link has a target attribute.<br> *Liên kết có thuộc tính target.* |
| 4 | **event listener** | /ɪˈvɛnt ˈlɪsənɚ/ | hàm lắng nghe sự kiện | Add an event listener to the button.<br> *Gắn hàm lắng nghe sự kiện vào nút.* |
| 5 | **event handler** | /ɪˈvɛnt ˈhændlɚ/ | hàm xử lý sự kiện | The event handler reads the input value.<br> *Hàm xử lý sự kiện đọc giá trị nhập.* |
| 6 | **event bubbling** | /ɪˈvɛnt ˈbʌbəlɪŋ/ | sự kiện nổi lên qua các phần tử cha | Event bubbling lets the parent receive the click.<br> *Event bubbling cho phép phần tử cha nhận sự kiện nhấp.* |
| 7 | **event delegation** | /ɪˈvɛnt ˌdɛləˈɡeɪʃən/ | ủy quyền xử lý sự kiện qua phần tử cha | We use event delegation for the list items.<br> *Chúng tôi dùng ủy quyền sự kiện cho các mục trong danh sách.* |
| 8 | **default action** | /dɪˈfɔlt ˈækʃən/ | hành động mặc định của trình duyệt | The default action opens the link.<br> *Hành động mặc định là mở liên kết.* |
| 9 | **scroll** | /skɹoʊl/ | cuộn nội dung | Scroll down to see the rest of the form.<br> *Cuộn xuống để xem phần còn lại của biểu mẫu.* |
| 10 | **focus** | /ˈfoʊkəs/ | trạng thái nhận tiêu điểm nhập liệu | The first input gets focus.<br> *Ô nhập đầu tiên nhận tiêu điểm.* |
| 11 | **blur event** | /blɝ ɪˈvɛnt/ | sự kiện mất tiêu điểm | The blur event runs after the input loses focus.<br> *Sự kiện blur xảy ra sau khi ô nhập mất tiêu điểm.* |
| 12 | **selection** | /səˈlɛkʃən/ | vùng được chọn | The editor highlights the selection.<br> *Trình soạn thảo làm nổi bật phần được chọn.* |
| 13 | **reflow** | /ˈɹiˌfloʊ/ | tính toán lại bố cục | Changing the element width triggers a reflow.<br> *Thay đổi chiều rộng phần tử khiến trình duyệt tính lại bố cục.* |
| 14 | **repaint** | /ˈɹiˌpeɪnt/ | vẽ lại nội dung hiển thị | The color change caused a repaint.<br> *Việc đổi màu khiến trình duyệt vẽ lại.* |
| 15 | **lazy loading** | /ˈleɪzi ˈloʊdɪŋ/ | chỉ tải tài nguyên khi cần | Lazy loading delays images below the fold.<br> *Lazy loading trì hoãn tải ảnh dưới vùng hiển thị ban đầu.* |
| 16 | **local storage** | /ˈloʊkəl ˈstɔɹədʒ/ | vùng lưu trữ cục bộ của trình duyệt | The app saves the theme in local storage.<br> *Ứng dụng lưu chủ đề trong vùng lưu trữ cục bộ.* |
| 17 | **cookie** | /ˈkʊki/ | mẩu dữ liệu cookie do trình duyệt lưu | Sign-in sets a session cookie.<br> *Khi đăng nhập, hệ thống đặt một cookie phiên.* |
| 18 | **service worker** | /ˈsɝvəs ˈwɝkɚ/ | tập lệnh nền trung gian xử lý sự kiện của ứng dụng web | The service worker caches the home page.<br> *Service worker lưu trang chủ vào bộ nhớ đệm.* |
| 19 | **offline mode** | /ˈɑˌflaɪn moʊd/ | chế độ ngoại tuyến | You can read saved articles in offline mode.<br> *Bạn có thể đọc bài đã lưu ở chế độ ngoại tuyến.* |
| 20 | **web manifest** | /wɛb ˈmænəˌfɛst/ | tệp mô tả cấu hình ứng dụng web | The web manifest defines the app icons.<br> *Tệp manifest định nghĩa biểu tượng của ứng dụng.* |

## Câu mẫu

> We use event delegation so one listener can handle clicks for the whole list.
>
> Chúng tôi ủy quyền xử lý sự kiện để một hàm lắng nghe có thể xử lý thao tác nhấp trên cả danh sách.

## Thực hành

Mô tả cách xử lý một cú nhấp vào nút trong giao diện. Hãy nói hoặc viết 2–3 câu tiếng Anh và dùng ít nhất 3 mục trong bảng.
