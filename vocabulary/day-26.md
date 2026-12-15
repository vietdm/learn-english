# Ngày 26 — Cơ sở dữ liệu

[← Ngày 25](day-25.md) · [Ngày 27 →](day-27.md)

| # | Từ hoặc cụm từ | IPA (Anh–Mỹ) | Nghĩa tiếng Việt | Ví dụ tiếng Anh và bản dịch |
| ---: | --- | --- | --- | --- |
| 1 | **database** | /ˈdeɪtəˌbeɪs/ | cơ sở dữ liệu | The database stores customer records.<br> *Cơ sở dữ liệu lưu hồ sơ khách hàng.* |
| 2 | **schema** | /ˈskimə/ | cấu trúc dữ liệu hoặc không gian tên trong cơ sở dữ liệu | The schema defines how the tables are organized.<br> *Lược đồ quy định cách tổ chức các bảng.* |
| 3 | **table** | /ˈteɪbəl/ | bảng | Orders are stored in a separate table.<br> *Đơn hàng được lưu trong một bảng riêng.* |
| 4 | **row** | /ɹoʊ/ | hàng, dòng dữ liệu | Each row represents one order.<br> *Mỗi hàng đại diện cho một đơn hàng.* |
| 5 | **column** | /ˈkɑləm/ | cột | The email column cannot be empty.<br> *Cột email không được để trống.* |
| 6 | **primary key** | /ˈpɹaɪˌmɛɹi ki/ | khóa chính | The order ID is the primary key.<br> *Mã đơn hàng là khóa chính.* |
| 7 | **foreign key** | /ˈfɔɹən ki/ | khóa ngoại | The customer ID is a foreign key in the orders table.<br> *Mã khách hàng là khóa ngoại trong bảng đơn hàng.* |
| 8 | **query** | /ˈkwiɹi/ | truy vấn | This query returns unpaid orders.<br> *Truy vấn này trả về các đơn hàng chưa thanh toán.* |
| 9 | **join** | /dʒɔɪn/ | phép kết hợp dữ liệu từ các bảng hoặc tập kết quả | Use a join to combine the two tables.<br> *Dùng phép kết hợp để ghép dữ liệu từ hai bảng.* |
| 10 | **index** | /ˈɪndɛks/ | chỉ mục | Add an index to the email column.<br> *Thêm chỉ mục cho cột email.* |
| 11 | **constraint** | /kənˈstɹeɪnt/ | ràng buộc | The constraint rejects negative quantities.<br> *Ràng buộc không cho phép số lượng âm.* |
| 12 | **unique** | /juˈnik/ | duy nhất, không trùng lặp | Each order number must be unique.<br> *Mỗi số đơn hàng phải là duy nhất.* |
| 13 | **transaction** | /tɹænˈzækʃən/ | giao dịch cơ sở dữ liệu | Both writes run in the same transaction.<br> *Cả hai thao tác ghi chạy trong cùng một giao dịch.* |
| 14 | **rollback** | /ˈɹoʊlˌbæk/ | hoàn tác một giao dịch hoặc thay đổi | A rollback undid the incomplete transaction.<br> *Thao tác rollback đã hoàn tác giao dịch chưa hoàn thành.* |
| 15 | **migration** | /maɪˈɡɹeɪʃən/ | thay đổi cấu trúc hoặc chuyển đổi dữ liệu có quản lý | The migration adds a new column.<br> *Bản migration thêm một cột mới.* |
| 16 | **duplicate** | /ˈdupləkət/ | bản ghi trùng, trùng lặp | I found a duplicate record in the table.<br> *Tôi tìm thấy một bản ghi trùng trong bảng.* |
| 17 | **filter** | /ˈfɪltɚ/ | lọc | Filter the results by customer ID.<br> *Lọc kết quả theo mã khách hàng.* |
| 18 | **sort** | /sɔɹt/ | sắp xếp | Sort orders by date.<br> *Sắp xếp đơn hàng theo ngày.* |
| 19 | **aggregate** | /ˈæɡɹəˌɡeɪt/ | tổng hợp dữ liệu | We aggregate sales by month.<br> *Chúng tôi tổng hợp doanh số theo tháng.* |
| 20 | **connection pool** | /kəˈnɛkʃən pul/ | nhóm kết nối được quản lý để tái sử dụng | The app gets a connection from the connection pool.<br> *Ứng dụng lấy một kết nối từ nhóm kết nối có sẵn.* |

## Câu mẫu

> The query uses a join to fetch the customer and their orders.
>
> Truy vấn dùng phép kết hợp để lấy thông tin khách hàng và các đơn hàng của họ.

## Thực hành

Mô tả cách bạn truy vấn đơn hàng của một khách hàng. Hãy nói hoặc viết 2–3 câu tiếng Anh và dùng ít nhất 3 mục trong bảng.

> Describe how you would retrieve a customer's orders.
