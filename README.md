# LearnEnglish — Ứng dụng Windows & Lộ trình học từ vựng tiếng Anh IPA (60 Giai đoạn · 1.200 từ)

Ứng dụng Windows dạng portable (**không cần cài đặt, giải nén là chạy ngay**) kết hợp lộ trình 60 giai đoạn (1.200 từ và cụm từ Anh–Mỹ) từ tiếng Anh đời sống đến tiếng Anh kỹ thuật dành cho lập trình viên fullstack. Toàn bộ dữ liệu, tiến độ học và kho 2.460 file âm thanh MP3 đều được lưu trữ hoàn toàn **offline** ngay trong thư mục dự án.

> **Tải bản chạy ngay (Windows x64 Portable):** [Releases — LearnEnglish v1.0.1](https://github.com/vietdm/learn-english/releases/latest) *(đã đóng gói sẵn `LearnEnglish.exe`, 60 giai đoạn và 2.460 file MP3 offline).*

## Tính năng chính của ứng dụng Windows

- **Lộ trình 60 Giai đoạn (1.200 từ vựng):** Hoàn thành giai đoạn hiện tại để mở khóa giai đoạn tiếp theo, đồng thời có thể xem và ôn lại bất kỳ giai đoạn nào đã mở.
- **2 chế độ học linh hoạt:**
  - **Chế độ Đầy đủ:** Hiển thị từ vựng, phiên âm IPA Anh–Mỹ, nghĩa tiếng Việt, câu ví dụ kèm bản dịch, hỗ trợ **3 tốc độ nghe (`1.0x`, `0.75x`, `0.5x`)** và chế độ **Nghe liên tiếp (Shadowing)**.
  - **Chế độ Smartcard:** Tự động xáo trộn thứ tự từ và trộn xen kẽ 2 chiều **Anh → Việt** / **Việt → Anh**, gợi ý 2 bước, theo dõi danh sách **Từ hay quên** và chỉ mở nút **Hoàn thành Giai đoạn** khi nhớ sạch 100% từ trong giai đoạn.
- **Phát âm offline chuẩn Anh–Mỹ:** Tích hợp sẵn giọng Neural `en-US-AndrewNeural` (MP3 offline cho từng từ, câu ví dụ và câu mẫu) cùng công cụ tự tạo MP3 khi thêm từ mới.
- **Quản lý Giai đoạn trực tiếp:** Thêm/sửa/xóa giai đoạn & từ vựng, dán bảng Markdown hàng loạt, tự lưu ra `data/stages/*.md` và tự sinh MP3 offline ngay khi lưu.
- **Trải nghiệm Windows tự nhiên:** Giao diện **Light / Dark mode** đồng bộ thanh tiêu đề Windows, chạy nền thu nhỏ xuống khay hệ thống (nhấn đúp để mở, chuột phải để Thoát), khởi động cùng Windows và **popup thông báo nhắc nhở học bài custom**.

## Hình ảnh giao diện

| Chế độ Học đầy đủ (Light Mode) | Luyện Smartcard (Dark Mode) |
| :---: | :---: |
| ![Chế độ Học đầy đủ](docs/screenshots/01-study-light.png) | ![Chế độ Smartcard](docs/screenshots/02-smartcard-dark.png) |

| Quản lý 60 Giai đoạn & MP3 offline | Cài đặt giọng đọc, chạy nền & nhắc học |
| :---: | :---: |
| ![Quản lý Giai đoạn](docs/screenshots/03-manager-dark.png) | ![Cài đặt ứng dụng](docs/screenshots/04-settings-dark.png) |

## Tự build & chạy từ mã nguồn

Yêu cầu: Windows 10/11, [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0) và Microsoft Edge WebView2 (có sẵn trên Windows).

```powershell
# Đóng gói bản portable vào thư mục app/ và tạo shortcut LearnEnglish.lnk
powershell -ExecutionPolicy Bypass -File scripts/publish.ps1

# (Tùy chọn) Tạo toàn bộ 2.460 file MP3 offline cho 60 giai đoạn vào data/audio/
dotnet .\app\LearnEnglish.dll --generate-audio

# Chạy kiểm thử đơn vị (56 tests)
dotnet build src/LearnEnglish.Tests/LearnEnglish.Tests.csproj
.\src\LearnEnglish.Tests\bin\Debug\net10.0\LearnEnglish.Tests.exe
```

## Cấu trúc dự án

- `src/LearnEnglish.Core/` — Thư viện lõi: parser/codec Markdown, lưu tiến độ nguyên tử, thuật toán Smartcard, tạo MP3 Edge Neural TTS và kiểm soát phạm vi thư mục dự án.
- `src/LearnEnglish.App/` — Ứng dụng WinForms + WebView2 (giao diện HTML/CSS/JS offline kèm font Nunito, khay hệ thống và thông báo custom).
- `src/LearnEnglish.Tests/` — Bộ kiểm thử tự động (xUnit v3).
- `data/stages/` — Dữ liệu 60 giai đoạn (`stage-01.md`..`stage-60.md`) dùng trực tiếp cho ứng dụng.
- `vocabulary/` — Bộ tài liệu gốc 60 ngày học (`day-01.md`..`day-60.md`).
- `scripts/publish.ps1` — Script đóng gói bản portable vào `app/`.

---

## Lộ trình từ vựng tiếng Anh trong 60 ngày

Học 20 từ hoặc cụm từ mỗi ngày, tổng cộng 1.200 mục. Ngày 01–30 đi từ tiếng Anh đời sống đến tiếng Anh công nghệ dành cho lập trình viên fullstack. Ngày 31–60 mở rộng thêm các tình huống đời sống và đi sâu vào tiếng Anh kỹ thuật.

## Cách học mỗi ngày

1. Đọc từ và phiên âm IPA, rồi đọc to câu ví dụ.
2. Che cột nghĩa và thử nhớ từ câu tiếng Anh. Sau đó nhìn bản dịch và thử nói lại bằng tiếng Anh.
3. Làm phần thực hành cuối bài. Dùng ít nhất ba mục mới để nói hoặc viết vài câu.
4. Trước khi học bài tiếp theo, ôn lại những mục còn khó.

IPA dùng một cách đọc Anh–Mỹ cho nghĩa và ngữ cảnh của từng bài. Dấu `ˈ` chỉ trọng âm chính, dấu `ˌ` chỉ trọng âm phụ khi được ghi. Cách nhấn trong một cụm từ có thể thay đổi theo câu. Nguồn đối chiếu âm vị gồm [Flite với từ điển CMU](https://github.com/festvox/flite) và [Cambridge Dictionary](https://dictionary.cambridge.org/pronunciation/english/) cho một số mục cần phân biệt cách đọc.

## Nghe và luyện IPA

[Bảng IPA Anh–Mỹ có âm thanh](https://toneperfect.app/english/ipa-chart) có mẫu nghe cho nguyên âm, nguyên âm đôi và phụ âm. Bấm vào ký hiệu để nghe từ mẫu rồi đọc hướng dẫn đặt lưỡi và môi. Thử đối chiếu /i/ trong *sheep* với /ɪ/ trong *ship*.

## Ngày 01–20 · Đời sống

| Ngày | Bài học |
| ---: | --- |
| 01 | [Sinh hoạt buổi sáng](vocabulary/day-01.md) |
| 02 | [Nhà cửa và việc nhà](vocabulary/day-02.md) |
| 03 | [Gia đình và bạn bè](vocabulary/day-03.md) |
| 04 | [Mua thực phẩm](vocabulary/day-04.md) |
| 05 | [Nấu ăn](vocabulary/day-05.md) |
| 06 | [Ăn ngoài và gọi món](vocabulary/day-06.md) |
| 07 | [Mua quần áo](vocabulary/day-07.md) |
| 08 | [Tiền bạc và thanh toán](vocabulary/day-08.md) |
| 09 | [Chỉ đường và địa điểm](vocabulary/day-09.md) |
| 10 | [Đi lại trong thành phố](vocabulary/day-10.md) |
| 11 | [Thời tiết và mùa](vocabulary/day-11.md) |
| 12 | [Cơ thể và triệu chứng thường gặp](vocabulary/day-12.md) |
| 13 | [Phòng khám và nhà thuốc](vocabulary/day-13.md) |
| 14 | [Cảm xúc và tâm trạng](vocabulary/day-14.md) |
| 15 | [Trò chuyện và phép lịch sự](vocabulary/day-15.md) |
| 16 | [Thời gian và kế hoạch](vocabulary/day-16.md) |
| 17 | [Sở thích và thời gian rảnh](vocabulary/day-17.md) |
| 18 | [Du lịch và khách sạn](vocabulary/day-18.md) |
| 19 | [Điện thoại, giao hàng và dịch vụ](vocabulary/day-19.md) |
| 20 | [Công việc hằng ngày](vocabulary/day-20.md) |

## Ngày 21–30 · Công nghệ

| Ngày | Bài học |
| ---: | --- |
| 21 | [Máy tính và thao tác với tệp](vocabulary/day-21.md) |
| 22 | [Internet và tài khoản](vocabulary/day-22.md) |
| 23 | [Lập trình cơ bản](vocabulary/day-23.md) |
| 24 | [Frontend và giao diện web](vocabulary/day-24.md) |
| 25 | [Backend và API](vocabulary/day-25.md) |
| 26 | [Cơ sở dữ liệu](vocabulary/day-26.md) |
| 27 | [Git và review code](vocabulary/day-27.md) |
| 28 | [Kiểm thử và gỡ lỗi](vocabulary/day-28.md) |
| 29 | [Triển khai và vận hành](vocabulary/day-29.md) |
| 30 | [Giao tiếp trong dự án phần mềm](vocabulary/day-30.md) |

## Ngày 31–45 · Đời sống mở rộng

| Ngày | Bài học |
| ---: | --- |
| 31 | [Thuê nhà và chuyển nhà](vocabulary/day-31.md) |
| 32 | [Sửa chữa và dụng cụ](vocabulary/day-32.md) |
| 33 | [Đồ uống và quán cà phê](vocabulary/day-33.md) |
| 34 | [Diện mạo và chăm sóc cá nhân](vocabulary/day-34.md) |
| 35 | [Sửa xe và lái xe](vocabulary/day-35.md) |
| 36 | [Ngân hàng và quản lý chi tiêu](vocabulary/day-36.md) |
| 37 | [Mua hàng và bảo hành](vocabulary/day-37.md) |
| 38 | [Chuyến bay và sân bay](vocabulary/day-38.md) |
| 39 | [Nuôi thú cưng](vocabulary/day-39.md) |
| 40 | [Học tập và kỹ năng](vocabulary/day-40.md) |
| 41 | [Giao tiếp và giải quyết bất đồng](vocabulary/day-41.md) |
| 42 | [Lời mời và sự kiện](vocabulary/day-42.md) |
| 43 | [Thể thao và luyện tập](vocabulary/day-43.md) |
| 44 | [Môi trường và phân loại rác](vocabulary/day-44.md) |
| 45 | [Email và phỏng vấn xin việc](vocabulary/day-45.md) |

## Ngày 46–60 · Công nghệ chuyên sâu

| Ngày | Bài học |
| ---: | --- |
| 46 | [Dòng lệnh Linux](vocabulary/day-46.md) |
| 47 | [Mạng và kết nối web](vocabulary/day-47.md) |
| 48 | [Java và hệ sinh thái JVM](vocabulary/day-48.md) |
| 49 | [JavaScript và TypeScript](vocabulary/day-49.md) |
| 50 | [Trình duyệt, sự kiện và thao tác DOM](vocabulary/day-50.md) |
| 51 | [Thiết kế API và xử lý lỗi](vocabulary/day-51.md) |
| 52 | [SQL và hiệu năng truy vấn](vocabulary/day-52.md) |
| 53 | [Dữ liệu, bộ nhớ đệm và hàng đợi](vocabulary/day-53.md) |
| 54 | [Git nâng cao và phát hành mã](vocabulary/day-54.md) |
| 55 | [Kiểm thử và chất lượng phần mềm](vocabulary/day-55.md) |
| 56 | [Container và hạ tầng đám mây](vocabulary/day-56.md) |
| 57 | [Quan sát hệ thống và xử lý sự cố](vocabulary/day-57.md) |
| 58 | [Quyền truy cập và bảo vệ dữ liệu](vocabulary/day-58.md) |
| 59 | [Thiết kế hệ thống và độ tin cậy](vocabulary/day-59.md) |
| 60 | [Trao đổi kỹ thuật và lập kế hoạch sản phẩm](vocabulary/day-60.md) |
