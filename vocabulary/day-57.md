# Ngày 57 — Quan sát hệ thống và xử lý sự cố

[← Ngày 56](day-56.md) · [Ngày 58 →](day-58.md)

| # | Từ hoặc cụm từ | IPA (Anh–Mỹ) | Nghĩa tiếng Việt | Ví dụ tiếng Anh và bản dịch |
| ---: | --- | --- | --- | --- |
| 1 | **observability** | /əbˌzɝvəˈbɪləti/ | khả năng hiểu trạng thái hệ thống qua tín hiệu bên ngoài | Better observability helped us diagnose the slowdown.<br> *Khả năng quan sát tốt hơn giúp chúng tôi chẩn đoán sự chậm trễ.* |
| 2 | **metric** | /ˈmɛtɹɪk/ | chỉ số đo lường | Request duration is a useful metric.<br> *Thời lượng yêu cầu là một chỉ số hữu ích.* |
| 3 | **structured log** | /ˈstɹʌktʃɚd lɔɡ/ | bản ghi có cấu trúc theo trường | The structured log includes a request ID.<br> *Bản ghi có cấu trúc chứa mã yêu cầu.* |
| 4 | **distributed trace** | /dɪˈstɹɪbjətəd tɹeɪs/ | dấu vết một yêu cầu qua nhiều dịch vụ | The distributed trace shows where the request slowed down.<br> *Dấu vết phân tán cho thấy yêu cầu chậm ở đâu.* |
| 5 | **span** | /spæn/ | một thao tác có thời lượng trong dấu vết | The longest span is the database call.<br> *Thao tác lâu nhất trong dấu vết là lời gọi cơ sở dữ liệu.* |
| 6 | **dashboard** | /ˈdæʃˌbɔɹd/ | bảng điều khiển hiển thị chỉ số | The dashboard shows live traffic.<br> *Bảng điều khiển hiển thị lưu lượng hiện tại.* |
| 7 | **threshold** | /ˈθɹɛˌʃoʊld/ | ngưỡng | The error rate crossed the threshold.<br> *Tỷ lệ lỗi vượt ngưỡng.* |
| 8 | **error rate** | /ˈɛɹɚ ɹeɪt/ | tỷ lệ lỗi | The error rate returned to normal.<br> *Tỷ lệ lỗi trở lại bình thường.* |
| 9 | **percentile** | /pɚˈsɛnˌtaɪl/ | phân vị | The ninety-fifth percentile rose after the deploy.<br> *Phân vị 95 tăng sau khi triển khai.* |
| 10 | **sampling** | /ˈsæmplɪŋ/ | việc lấy mẫu | Sampling reduces the volume of traces we store.<br> *Lấy mẫu làm giảm lượng dấu vết chúng tôi lưu.* |
| 11 | **incident** | /ˈɪnsədənt/ | sự cố | An incident affected checkout this morning.<br> *Một sự cố ảnh hưởng đến thanh toán sáng nay.* |
| 12 | **outage** | /ˈaʊtədʒ/ | đợt gián đoạn dịch vụ | The outage lasted fifteen minutes.<br> *Đợt gián đoạn kéo dài mười lăm phút.* |
| 13 | **degradation** | /ˌdɛɡɹəˈdeɪʃən/ | suy giảm chất lượng dịch vụ | We saw a brief degradation in search performance.<br> *Hiệu năng tìm kiếm suy giảm trong chốc lát.* |
| 14 | **on call** | /ɑn kɔl/ | đang trực sẵn sàng xử lý sự cố | I'm on call this weekend.<br> *Cuối tuần này tôi trực xử lý sự cố.* |
| 15 | **escalate** | /ˈɛskəˌleɪt/ | chuyển vấn đề lên cấp hoặc nhóm có trách nhiệm | Escalate the incident to the database team.<br> *Chuyển sự cố cho nhóm cơ sở dữ liệu xử lý.* |
| 16 | **mitigate** | /ˈmɪtəˌɡeɪt/ | giảm tác động | We switched traffic to mitigate the outage.<br> *Chúng tôi chuyển hướng lưu lượng để giảm tác động của sự cố.* |
| 17 | **runbook** | /ˈɹʌnˌbʊk/ | tài liệu hướng dẫn thao tác vận hành | The runbook explains how to restart the service.<br> *Tài liệu vận hành hướng dẫn cách khởi động lại dịch vụ.* |
| 18 | **service level objective** | /ˈsɝvəs ˈlɛvəl əbˈdʒɛktɪv/ | mục tiêu mức dịch vụ, SLO | Our service level objective covers availability.<br> *Mục tiêu mức dịch vụ của chúng tôi có xét đến tính sẵn sàng.* |
| 19 | **error budget** | /ˈɛɹɚ ˈbʌdʒət/ | mức lỗi hoặc gián đoạn cho phép theo mục tiêu | The outage used part of our error budget.<br> *Đợt gián đoạn tiêu tốn một phần mức lỗi cho phép.* |
| 20 | **time to recovery** | /taɪm tə ɹəˈkʌvɚi/ | thời gian cần để khôi phục | The report includes the time to recovery.<br> *Báo cáo có ghi thời gian cần để khôi phục.* |

## Câu mẫu

> The dashboard showed a spike in the error rate, and the distributed trace pointed to the database.
>
> Bảng điều khiển cho thấy tỷ lệ lỗi tăng vọt, và dấu vết phân tán chỉ tới cơ sở dữ liệu.

## Thực hành

Viết báo cáo ngắn nêu tín hiệu phát hiện sự cố, tác động và thời điểm khôi phục. Hãy nói hoặc viết 2–3 câu tiếng Anh và dùng ít nhất 3 mục trong bảng.
