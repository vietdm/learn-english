# Ngày 59 — Thiết kế hệ thống và độ tin cậy

[← Ngày 58](day-58.md) · [Ngày 60 →](day-60.md)

| # | Từ hoặc cụm từ | IPA (Anh–Mỹ) | Nghĩa tiếng Việt | Ví dụ tiếng Anh và bản dịch |
| ---: | --- | --- | --- | --- |
| 1 | **system design** | /ˈsɪstəm dɪˈzaɪn/ | thiết kế hệ thống | We discussed the system design before coding.<br> *Chúng tôi thảo luận thiết kế hệ thống trước khi viết mã.* |
| 2 | **scalability** | /ˌskeɪləˈbɪləti/ | khả năng mở rộng quy mô | We considered scalability early in the design.<br> *Chúng tôi xem xét khả năng mở rộng ngay từ đầu.* |
| 3 | **horizontal scaling** | /ˌhɔɹəˈzɑntəl ˈskeɪlɪŋ/ | mở rộng bằng cách tăng số máy hoặc phiên bản | Horizontal scaling adds more instances.<br> *Mở rộng ngang tăng số lượng phiên bản chạy.* |
| 4 | **vertical scaling** | /ˈvɝtɪkəl ˈskeɪlɪŋ/ | mở rộng bằng cách tăng tài nguyên trên máy hiện có | Vertical scaling gives the server more memory.<br> *Mở rộng dọc cấp thêm bộ nhớ cho máy chủ.* |
| 5 | **redundancy** | /ɹɪˈdʌndənsi/ | bố trí thành phần dự phòng | We added redundancy to the network.<br> *Chúng tôi bổ sung thành phần dự phòng cho mạng.* |
| 6 | **failover** | /ˈfeɪlˌoʊvɚ/ | chuyển sang thành phần dự phòng khi có lỗi | Failover moved traffic to the backup server.<br> *Cơ chế dự phòng chuyển lưu lượng sang máy chủ dự phòng.* |
| 7 | **fault tolerance** | /fɔlt ˈtɑlɚəns/ | khả năng chịu lỗi | Redundant workers improve fault tolerance.<br> *Các tiến trình dự phòng giúp tăng khả năng chịu lỗi.* |
| 8 | **single point of failure** | /ˈsɪŋɡəl pɔɪnt əv ˈfeɪljɚ/ | điểm lỗi đơn có thể làm gián đoạn cả hệ thống | The only database server is a single point of failure.<br> *Máy chủ cơ sở dữ liệu duy nhất là một điểm lỗi đơn.* |
| 9 | **bottleneck** | /ˈbɑtəlˌnɛk/ | điểm nghẽn | Disk writes became the bottleneck.<br> *Việc ghi đĩa trở thành điểm nghẽn.* |
| 10 | **replication** | /ˌɹɛpləˈkeɪʃən/ | nhân bản dữ liệu | Replication copies writes to a second node.<br> *Cơ chế nhân bản sao chép thao tác ghi sang nút thứ hai.* |
| 11 | **replication lag** | /ˌɹɛpləˈkeɪʃən læɡ/ | độ trễ nhân bản | Replication lag reached two seconds.<br> *Độ trễ nhân bản đạt hai giây.* |
| 12 | **partitioning** | /pɑɹˈtɪʃənɪŋ/ | phân chia dữ liệu thành các phần | Partitioning lets us manage each month separately.<br> *Phân vùng cho phép quản lý dữ liệu từng tháng riêng.* |
| 13 | **sharding** | /ˈʃɑɹdɪŋ/ | phân mảnh dữ liệu qua nhiều nút | Sharding spreads customer data across nodes.<br> *Phân mảnh phân bố dữ liệu khách hàng qua nhiều nút.* |
| 14 | **eventual consistency** | /əˈvɛntʃuəl kənˈsɪstənsi/ | tính nhất quán đạt được sau một khoảng thời gian | The cache uses eventual consistency.<br> *Bộ nhớ đệm áp dụng mô hình nhất quán sau một khoảng thời gian.* |
| 15 | **data integrity** | /ˈdeɪtə ɪnˈtɛɡɹəti/ | tính toàn vẹn dữ liệu | Constraints help maintain data integrity.<br> *Các ràng buộc giúp duy trì tính toàn vẹn dữ liệu.* |
| 16 | **circuit breaker** | /ˈsɝkət ˈbɹeɪkɚ/ | cơ chế tạm dừng gọi dịch vụ đang lỗi | The circuit breaker paused requests to the failing service.<br> *Cơ chế ngắt mạch tạm dừng gửi yêu cầu đến dịch vụ đang lỗi.* |
| 17 | **graceful degradation** | /ˈɡɹeɪsfəl ˌdɛɡɹəˈdeɪʃən/ | duy trì chức năng cốt lõi khi một phần bị suy giảm | Graceful degradation keeps search usable without recommendations.<br> *Cơ chế suy giảm có kiểm soát giữ cho tìm kiếm vẫn dùng được khi phần đề xuất gặp lỗi.* |
| 18 | **backpressure** | /ˈbækˌpɹɛʃɚ/ | tín hiệu hoặc cơ chế làm chậm bên gửi khi bên nhận quá tải | Backpressure slows the producer when the queue fills up.<br> *Backpressure làm bên gửi chậm lại khi hàng đợi đầy.* |
| 19 | **capacity planning** | /kəˈpæsəti ˈplænɪŋ/ | lập kế hoạch năng lực hệ thống | Capacity planning starts with expected traffic.<br> *Lập kế hoạch năng lực bắt đầu từ lưu lượng dự kiến.* |
| 20 | **disaster recovery** | /dɪˈzæstɚ ɹəˈkʌvɚi/ | khôi phục sau sự cố nghiêm trọng | We practiced disaster recovery last week.<br> *Tuần trước chúng tôi diễn tập khôi phục sau sự cố nghiêm trọng.* |

## Câu mẫu

> Failover moved traffic away from the failed node so the service could keep running.
>
> Cơ chế dự phòng chuyển lưu lượng khỏi nút bị lỗi để dịch vụ tiếp tục hoạt động.

## Thực hành

Mô tả cách dịch vụ tiếp tục hoạt động khi một thành phần gặp lỗi. Hãy nói hoặc viết 2–3 câu tiếng Anh và dùng ít nhất 3 mục trong bảng.
