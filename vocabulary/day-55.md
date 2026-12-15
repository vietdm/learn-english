# Ngày 55 — Kiểm thử và chất lượng phần mềm

[← Ngày 54](day-54.md) · [Ngày 56 →](day-56.md)

| # | Từ hoặc cụm từ | IPA (Anh–Mỹ) | Nghĩa tiếng Việt | Ví dụ tiếng Anh và bản dịch |
| ---: | --- | --- | --- | --- |
| 1 | **test suite** | /tɛst swit/ | bộ bài kiểm thử | Run the test suite before merging.<br> *Chạy bộ kiểm thử trước khi hợp nhất.* |
| 2 | **test runner** | /tɛst ˈɹʌnɚ/ | công cụ chạy kiểm thử | The test runner prints a summary.<br> *Công cụ chạy kiểm thử in bản tổng kết.* |
| 3 | **smoke test** | /smoʊk tɛst/ | bài kiểm tra nhanh các chức năng thiết yếu | A smoke test checks whether the app starts.<br> *Bài kiểm tra nhanh xác nhận ứng dụng khởi động được.* |
| 4 | **acceptance test** | /ækˈsɛptəns tɛst/ | bài kiểm thử nghiệm thu | An acceptance test confirms the checkout works as specified.<br> *Kiểm thử nghiệm thu xác nhận thanh toán hoạt động theo yêu cầu.* |
| 5 | **exploratory testing** | /ɪkˈsplɔɹəˌtɔɹi ˈtɛstɪŋ/ | kiểm thử thăm dò | Exploratory testing uncovered a layout issue.<br> *Kiểm thử thăm dò phát hiện một vấn đề bố cục.* |
| 6 | **negative test** | /ˈnɛɡətɪv tɛst/ | bài kiểm thử đầu vào hoặc hành vi không hợp lệ | This negative test submits an empty form.<br> *Bài kiểm thử này gửi biểu mẫu trống.* |
| 7 | **boundary value** | /ˈbaʊndɚi ˈvælju/ | giá trị biên | Zero is a boundary value in this case.<br> *Không là một giá trị biên trong trường hợp này.* |
| 8 | **test data** | /tɛst ˈdeɪtə/ | dữ liệu kiểm thử | Generate fresh test data for each run.<br> *Tạo dữ liệu mới cho mỗi lần chạy kiểm thử.* |
| 9 | **test double** | /tɛst ˈdʌbəl/ | đối tượng thay thế trong kiểm thử | A test double stands in for the email sender.<br> *Đối tượng thay thế đứng vào chỗ bộ gửi email.* |
| 10 | **stub** | /stʌb/ | đối tượng hoặc hàm giả trả kết quả định sẵn | The stub returns the same user every time.<br> *Hàm giả trả về cùng một người dùng mỗi lần.* |
| 11 | **flaky test** | /ˈfleɪki tɛst/ | bài kiểm thử lúc đỗ lúc trượt | The flaky test failed again in CI.<br> *Bài kiểm thử thiếu ổn định lại thất bại trong CI.* |
| 12 | **test isolation** | /tɛst ˌaɪsəˈleɪʃən/ | sự cô lập giữa các bài kiểm thử | Test isolation keeps one test from altering another.<br> *Cô lập kiểm thử giúp một bài không làm thay đổi bài khác.* |
| 13 | **tear down** | /tɛɹ daʊn/ | dọn tài nguyên sau kiểm thử | Tear down the temporary database after the test.<br> *Dọn cơ sở dữ liệu tạm sau bài kiểm thử.* |
| 14 | **baseline** | /ˈbeɪˌslaɪn/ | mốc chuẩn để đối chiếu | Save these results as a baseline.<br> *Lưu các kết quả này làm mốc đối chiếu.* |
| 15 | **benchmark** | /ˈbɛntʃˌmɑɹk/ | bài đo hiệu năng | The benchmark measures how many requests we can handle.<br> *Bài đo xác định hệ thống xử lý được bao nhiêu yêu cầu.* |
| 16 | **load test** | /loʊd tɛst/ | kiểm thử dưới tải dự kiến | The load test simulates weekday traffic.<br> *Kiểm thử tải mô phỏng lưu lượng ngày thường.* |
| 17 | **stress test** | /stɹɛs tɛst/ | kiểm thử dưới tải vượt mức thông thường | The stress test found the system's limit.<br> *Kiểm thử quá tải tìm ra giới hạn của hệ thống.* |
| 18 | **assert** | /əˈsɝt/ | khẳng định và kiểm tra một điều kiện trong mã | Assert that the response contains one item.<br> *Kiểm tra rằng phản hồi chứa đúng một mục.* |
| 19 | **pass rate** | /pæs ɹeɪt/ | tỷ lệ đạt | The report shows the pass rate for each browser.<br> *Báo cáo cho biết tỷ lệ đạt theo từng trình duyệt.* |
| 20 | **false positive** | /fɔls ˈpɑzətɪv/ | kết quả dương tính giả | The scanner reported a false positive.<br> *Công cụ quét báo một kết quả dương tính giả.* |

## Câu mẫu

> The smoke test passed, but a flaky test failed in the test suite.
>
> Bài kiểm tra nhanh đã đạt, nhưng một bài kiểm thử thiếu ổn định trong bộ kiểm thử bị trượt.

## Thực hành

Giải thích cách kiểm thử một biểu mẫu trước khi đưa vào sử dụng. Hãy nói hoặc viết 2–3 câu tiếng Anh và dùng ít nhất 3 mục trong bảng.
