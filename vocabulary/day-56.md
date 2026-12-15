# Ngày 56 — Container và hạ tầng đám mây

[← Ngày 55](day-55.md) · [Ngày 57 →](day-57.md)

| # | Từ hoặc cụm từ | IPA (Anh–Mỹ) | Nghĩa tiếng Việt | Ví dụ tiếng Anh và bản dịch |
| ---: | --- | --- | --- | --- |
| 1 | **base image** | /beɪs ˈɪmədʒ/ | ảnh nền dùng để dựng ảnh container mới | We use a slim base image.<br> *Chúng tôi dùng ảnh nền dung lượng nhỏ.* |
| 2 | **image registry** | /ˈɪmədʒ ˈɹɛdʒɪstɹi/ | kho lưu ảnh container | Push the image to the registry.<br> *Đẩy ảnh container lên kho lưu ảnh.* |
| 3 | **image layer** | /ˈɪmədʒ ˈleɪɚ/ | lớp trong ảnh container | The last image layer contains the app.<br> *Lớp ảnh cuối chứa ứng dụng.* |
| 4 | **build context** | /bɪld ˈkɑntɛkst/ | tập tệp có sẵn cho quá trình dựng ảnh | Keep large test files out of the build context.<br> *Không đưa tệp kiểm thử lớn vào tập tệp build.* |
| 5 | **container runtime** | /kənˈteɪnɚ ˈɹʌnˌtaɪm/ | phần mềm thực thi container | The container runtime starts the workload.<br> *Phần mềm thực thi container khởi chạy ứng dụng.* |
| 6 | **volume** | /ˈvɑljum/ | vùng lưu trữ gắn vào container | Use a volume for database files.<br> *Dùng volume cho các tệp cơ sở dữ liệu.* |
| 7 | **mount point** | /maʊnt pɔɪnt/ | điểm gắn hệ thống tệp | The mount point is inside the container.<br> *Điểm gắn hệ thống tệp nằm trong container.* |
| 8 | **port mapping** | /pɔɹt ˈmæpɪŋ/ | ánh xạ cổng máy chủ vào cổng container | Check the port mapping before opening the app.<br> *Kiểm tra ánh xạ cổng trước khi mở ứng dụng.* |
| 9 | **resource limit** | /ˈɹisɔɹs ˈlɪmət/ | giới hạn tài nguyên | The workload hit its memory resource limit.<br> *Ứng dụng chạm giới hạn bộ nhớ được cấp.* |
| 10 | **orchestration** | /ˌɔɹkəˈstɹeɪʃən/ | điều phối việc chạy các ứng dụng hay container | Orchestration handles where workloads run.<br> *Hệ thống điều phối quyết định nơi các ứng dụng chạy.* |
| 11 | **cluster** | /ˈklʌstɚ/ | cụm máy hoặc nút | The cluster has three nodes.<br> *Cụm có ba nút.* |
| 12 | **replica** | /ˈɹɛplɪkə/ | bản sao đang chạy | We added a replica to handle more requests.<br> *Chúng tôi thêm một bản sao để xử lý thêm yêu cầu.* |
| 13 | **autoscaling** | /ˈɔtoʊˌskeɪlɪŋ/ | tự động điều chỉnh quy mô theo tải | Autoscaling added two replicas at noon.<br> *Cơ chế tự động điều chỉnh quy mô thêm hai bản sao lúc trưa.* |
| 14 | **readiness probe** | /ˈɹɛdinəs pɹoʊb/ | phép kiểm tra mức sẵn sàng nhận lưu lượng | The readiness probe failed during startup.<br> *Phép kiểm tra sẵn sàng thất bại lúc khởi động.* |
| 15 | **liveness probe** | /ˈlaɪvnəs pɹoʊb/ | phép kiểm tra ứng dụng còn hoạt động | The liveness probe checks whether the app is still running.<br> *Phép kiểm tra liveness xác định ứng dụng còn hoạt động hay không.* |
| 16 | **rolling update** | /ˈɹoʊlɪŋ əpˈdeɪt/ | cập nhật lần lượt từng phần | A rolling update replaced one replica at a time.<br> *Đợt cập nhật lần lượt thay từng bản sao một.* |
| 17 | **managed service** | /ˈmænədʒd ˈsɝvəs/ | dịch vụ có nhà cung cấp quản lý vận hành | We use a managed service for the database.<br> *Chúng tôi dùng dịch vụ có nhà cung cấp quản lý cơ sở dữ liệu.* |
| 18 | **region** | /ˈɹidʒən/ | khu vực địa lý của hạ tầng đám mây | We deployed the app in a nearby region.<br> *Chúng tôi triển khai ứng dụng ở một khu vực gần.* |
| 19 | **availability zone** | /əˌveɪləˈbɪləti zoʊn/ | vùng hạ tầng biệt lập trong một khu vực | The backup runs in another availability zone.<br> *Bản sao dự phòng chạy trong một vùng hạ tầng khác.* |
| 20 | **infrastructure as code** | /ˈɪnfɹəˌstɹʌktʃɚ æz koʊd/ | quản lý hạ tầng bằng mã | We use infrastructure as code to define the network.<br> *Chúng tôi dùng mã để định nghĩa hạ tầng mạng.* |

## Câu mẫu

> The rolling update waits for the readiness probe before sending traffic to each new replica.
>
> Đợt cập nhật lần lượt đợi kiểm tra sẵn sàng trước khi gửi lưu lượng đến mỗi bản sao mới.

## Thực hành

Mô tả cách chạy ứng dụng trong container và lưu dữ liệu lâu dài. Hãy nói hoặc viết 2–3 câu tiếng Anh và dùng ít nhất 3 mục trong bảng.
