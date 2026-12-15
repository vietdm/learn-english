# Ngày 54 — Git nâng cao và phát hành mã

[← Ngày 53](day-53.md) · [Ngày 55 →](day-55.md)

| # | Từ hoặc cụm từ | IPA (Anh–Mỹ) | Nghĩa tiếng Việt | Ví dụ tiếng Anh và bản dịch |
| ---: | --- | --- | --- | --- |
| 1 | **cherry-pick** | /ˈtʃɛɹi pɪk/ | áp dụng thay đổi của một commit được chọn | We cherry-picked the fix onto the release branch.<br> *Chúng tôi áp dụng riêng commit sửa lỗi vào nhánh phát hành.* |
| 2 | **squash** | /skwɑʃ/ | gộp nhiều commit thành một | Squash the small commits before merging.<br> *Gộp các commit nhỏ trước khi hợp nhất.* |
| 3 | **amend** | /əˈmɛnd/ | sửa commit cuối | I amended the last commit message.<br> *Tôi sửa thông điệp của commit cuối.* |
| 4 | **commit hash** | /kəˈmɪt hæʃ/ | mã băm định danh commit | Copy the commit hash from the log.<br> *Sao chép mã băm commit trong lịch sử.* |
| 5 | **commit message** | /kəˈmɪt ˈmɛsədʒ/ | thông điệp mô tả commit | The commit message explains the change.<br> *Thông điệp commit giải thích thay đổi.* |
| 6 | **branch protection** | /bɹæntʃ pɹəˈtɛkʃən/ | quy tắc bảo vệ nhánh | Branch protection requires a review here.<br> *Quy tắc bảo vệ nhánh yêu cầu review ở đây.* |
| 7 | **merge commit** | /mɝdʒ kəˈmɪt/ | commit hợp nhất nhiều lịch sử | The merge commit has two parents.<br> *Commit hợp nhất có hai commit cha.* |
| 8 | **fast-forward merge** | /ˌfæstˈfɔɹwɚd mɝdʒ/ | hợp nhất bằng cách tiến tham chiếu nhánh | A fast-forward merge moved main to the new commit.<br> *Hợp nhất fast-forward đưa main tới commit mới.* |
| 9 | **detached HEAD** | /dɪˈtætʃt hɛd/ | trạng thái HEAD trỏ thẳng vào commit | I ended up in detached HEAD after checking out a tag.<br> *Tôi vào trạng thái detached HEAD sau khi checkout một tag.* |
| 10 | **tracking branch** | /ˈtɹækɪŋ bɹæntʃ/ | nhánh có liên kết theo dõi một nhánh khác | The tracking branch follows the remote branch.<br> *Nhánh theo dõi bám theo nhánh từ xa.* |
| 11 | **fork a repository** | /fɔɹk ə ɹiˈpɑzəˌtɔɹi/ | tạo bản sao kho mã dưới tài khoản khác | I forked a repository to propose a change.<br> *Tôi fork một kho mã để đề xuất thay đổi.* |
| 12 | **blame** | /bleɪm/ | tra lịch sử người hoặc commit sửa từng dòng | Git blame shows who last changed this line.<br> *Git blame cho biết ai sửa dòng này lần cuối.* |
| 13 | **reflog** | /ˈɹɛfˌlɑɡ/ | nhật ký thay đổi tham chiếu Git cục bộ | The reflog helped me find the old commit.<br> *Reflog giúp tôi tìm được commit cũ.* |
| 14 | **changelog** | /ˈtʃeɪndʒˌlɑɡ/ | nhật ký các thay đổi theo phiên bản | Add this feature to the changelog.<br> *Thêm tính năng này vào nhật ký thay đổi.* |
| 15 | **release notes** | /ɹiˈlis noʊts/ | ghi chú phát hành cho người dùng | The release notes describe the migration.<br> *Ghi chú phát hành mô tả việc chuyển đổi.* |
| 16 | **semantic versioning** | /sɪˈmæntɪk ˈvɝʒənɪŋ/ | quy ước phiên bản major, minor, patch | The library follows semantic versioning.<br> *Thư viện tuân theo quy ước phiên bản ngữ nghĩa.* |
| 17 | **major version** | /ˈmeɪdʒɚ ˈvɝʒən/ | số phiên bản chính | The breaking change increases the major version.<br> *Thay đổi mất tương thích làm tăng số phiên bản chính.* |
| 18 | **minor version** | /ˈmaɪnɚ ˈvɝʒən/ | số phiên bản phụ | The new feature increases the minor version.<br> *Tính năng mới làm tăng số phiên bản phụ.* |
| 19 | **patch release** | /pætʃ ɹiˈlis/ | bản phát hành vá lỗi | The patch release includes the bug fix.<br> *Bản phát hành vá chứa bản sửa lỗi.* |
| 20 | **release candidate** | /ɹiˈlis ˈkændədeɪt/ | bản ứng viên phát hành | We're testing the first release candidate.<br> *Chúng tôi đang kiểm thử bản ứng viên phát hành đầu tiên.* |

## Câu mẫu

> We cherry-picked the fix and documented it in the release notes.
>
> Chúng tôi áp dụng riêng commit sửa lỗi và ghi lại trong ghi chú phát hành.

## Thực hành

Giải thích lịch sử thay đổi của một nhánh và cách đưa bản sửa vào bản phát hành. Hãy nói hoặc viết 2–3 câu tiếng Anh và dùng ít nhất 3 mục trong bảng.
