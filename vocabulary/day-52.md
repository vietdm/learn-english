# Ngày 52 — SQL và hiệu năng truy vấn

[← Ngày 51](day-51.md) · [Ngày 53 →](day-53.md)

| # | Từ hoặc cụm từ | IPA (Anh–Mỹ) | Nghĩa tiếng Việt | Ví dụ tiếng Anh và bản dịch |
| ---: | --- | --- | --- | --- |
| 1 | **execution plan** | /ˌɛksəˈkjuʃən plæn/ | kế hoạch thực thi truy vấn | Read the execution plan before changing the query.<br> *Đọc kế hoạch thực thi trước khi sửa truy vấn.* |
| 2 | **full table scan** | /fʊl ˈteɪbəl skæn/ | thao tác quét toàn bảng | The query performs a full table scan.<br> *Truy vấn thực hiện quét toàn bảng.* |
| 3 | **composite index** | /kəmˈpɑzət ˈɪndɛks/ | chỉ mục gồm nhiều cột | We added a composite index on customer and date.<br> *Chúng tôi thêm chỉ mục ghép trên cột khách hàng và ngày.* |
| 4 | **sequential scan** | /səˈkwɛntʃəl skæn/ | quét tuần tự | The planner chose a sequential scan.<br> *Bộ lập kế hoạch chọn quét tuần tự.* |
| 5 | **cardinality** | /ˌkɑɹdəˈnæləti/ | số lượng phần tử hoặc số hàng ước tính, tùy ngữ cảnh | The plan shows the estimated cardinality.<br> *Kế hoạch cho biết số hàng ước tính.* |
| 6 | **selectivity** | /səˌlɛkˈtɪvəti/ | mức chọn lọc của điều kiện | The filter has high selectivity.<br> *Điều kiện lọc có tính chọn lọc cao.* |
| 7 | **subquery** | /ˈsʌbkɚi/ | truy vấn con | The subquery returns the latest order date.<br> *Truy vấn con trả về ngày đặt hàng gần nhất.* |
| 8 | **common table expression** | /ˈkɑmən ˈteɪbəl ɪkˈspɹɛʃən/ | biểu thức bảng chung, CTE | A common table expression makes the query easier to read.<br> *Biểu thức bảng chung giúp truy vấn dễ đọc hơn.* |
| 9 | **view** | /vju/ | khung nhìn cơ sở dữ liệu | The view exposes only public fields.<br> *Khung nhìn chỉ hiển thị các trường công khai.* |
| 10 | **materialized view** | /məˈtɪɹiəˌlaɪzd vju/ | khung nhìn có kết quả được lưu | We refresh the materialized view every night.<br> *Chúng tôi làm mới khung nhìn vật hóa mỗi đêm.* |
| 11 | **window function** | /ˈwɪndoʊ ˈfʌŋkʃən/ | hàm cửa sổ | The window function ranks orders by date.<br> *Hàm cửa sổ xếp thứ hạng đơn hàng theo ngày.* |
| 12 | **group by** | /ɡɹup baɪ/ | mệnh đề nhóm hàng theo giá trị | Use GROUP BY to count orders per customer.<br> *Dùng GROUP BY để đếm đơn hàng theo khách.* |
| 13 | **having clause** | /ˈhævɪŋ klɔz/ | mệnh đề lọc sau khi nhóm | The HAVING clause keeps groups with at least three orders.<br> *Mệnh đề HAVING giữ các nhóm có ít nhất ba đơn.* |
| 14 | **inner join** | /ˈɪnɚ dʒɔɪn/ | phép kết chỉ lấy các cặp khớp điều kiện | An inner join excludes unmatched rows.<br> *Phép kết trong bỏ các hàng không khớp.* |
| 15 | **left join** | /lɛft dʒɔɪn/ | phép kết giữ mọi hàng từ phía trái | The left join keeps customers with no orders.<br> *Phép kết trái giữ cả khách hàng chưa có đơn.* |
| 16 | **null value** | /nʌl ˈvælju/ | giá trị NULL, biểu thị sự vắng mặt của giá trị | A null value means the date is unknown here.<br> *Ở đây NULL có nghĩa là chưa biết ngày.* |
| 17 | **bind parameter** | /baɪnd pɚˈæmətɚ/ | tham số được gắn giá trị khi thực thi | Pass the customer ID as a bind parameter.<br> *Truyền mã khách hàng dưới dạng tham số được gắn giá trị.* |
| 18 | **prepared statement** | /pɹiˈpɛɹd ˈsteɪtmənt/ | câu lệnh được chuẩn bị trước | Use a prepared statement for repeated inserts.<br> *Dùng câu lệnh chuẩn bị trước cho các lần chèn lặp lại.* |
| 19 | **lock contention** | /lɑk kənˈtɛnʃən/ | tranh chấp khi nhiều thao tác cần cùng khóa | The writes slowed down because of lock contention.<br> *Các thao tác ghi chậm đi do tranh chấp khóa.* |
| 20 | **deadlock** | /ˈdɛdˌlɑk/ | bế tắc do các bên chờ khóa của nhau | The two transactions ended in a deadlock.<br> *Hai giao dịch rơi vào bế tắc.* |

## Câu mẫu

> The execution plan showed a full table scan, so we tested a composite index.
>
> Kế hoạch thực thi cho thấy truy vấn quét toàn bảng, nên chúng tôi thử dùng chỉ mục ghép.

## Thực hành

Mô tả cách đọc kế hoạch thực thi và tìm truy vấn chậm. Hãy nói hoặc viết 2–3 câu tiếng Anh và dùng ít nhất 3 mục trong bảng.
