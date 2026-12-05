# MyStudyApp

Ứng dụng desktop ôn tập trắc nghiệm, chạy hoàn toàn offline trên Windows. Hỗ trợ tự tạo môn học và câu hỏi (hoặc import từ CSV/Excel), rồi luyện tập từng lượt. Mỗi lượt lấy ngẫu nhiên hoặc ưu tiên những câu đã sai và chưa làm.

![Màn hình Subjects](docs/images/01-subjects.png)

## Tính năng

- **Quản lý môn học**: mỗi môn hiển thị số câu đúng, sai và tổng số câu.
- **Soạn câu hỏi**: đúng 4 lựa chọn A–D, một đáp án đúng, giải thích tùy chọn. Kiểm tra dữ liệu ngay khi nhập.
- **Import hàng loạt**: đọc `.csv` (RFC 4180, UTF-8) và `.xlsx`. Ghi all-or-nothing: chỉ cần một dòng lỗi là không có gì được lưu.
- **Luyện tập**: chọn số câu mỗi lượt (1–1000, mặc định 30) và chế độ lấy câu: ngẫu nhiên toàn bộ, hoặc ưu tiên ôn tập (câu sai và chưa làm lấy trước).
- **Chấm điểm tức thì**: chốt đáp án là biết đúng/sai kèm giải thích; trạng thái câu hỏi cập nhật ngay.
- **Xem lại**: tổng kết tỷ lệ đúng và duyệt lại từng câu, lọc theo đúng/sai.
- **Bàn phím**: `Ctrl+1/2/3` chuyển tab, `Ctrl+N` tạo câu hỏi, `Ctrl+I` mở Import; trong lúc làm bài, phím `1`–`4` chọn đáp án, `Enter` chốt và sang câu tiếp.

## Cài đặt

Tải bản phát hành mới nhất, giải nén và chạy `MyStudyApp.exe`. Bản phát hành tự chứa runtime, không cần cài .NET.

Nếu tự build:

```powershell
dotnet publish src/MyStudyApp/MyStudyApp.csproj -c Release -r win-x64 --self-contained -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true
```

Kết quả là một file `MyStudyApp.exe` ~46 MB (đã nén trong bundle) nằm trong `src/MyStudyApp/bin/Release/net8.0/win-x64/publish/`.

## Hướng dẫn sử dụng

### 1. Tạo môn học

Mở tab **Subjects**, bấm **New subject** và đặt tên. Tên môn không phân biệt hoa thường và không được trùng.

![Màn hình Subjects](docs/images/01-subjects.png)

### 2. Thêm câu hỏi

Vào tab **Questions**, bấm **New question**. Nhập nội dung câu hỏi, 4 lựa chọn A–D, đánh dấu đáp án đúng, và thêm giải thích nếu muốn.

![Soạn câu hỏi](docs/images/07-editor.png)

Danh sách câu hỏi hiển thị trạng thái của từng câu — **Correct**, **Incorrect** hoặc chưa làm — và cho phép sửa hoặc xoá.

![Danh sách câu hỏi](docs/images/02-questions.png)

### 3. Import từ file

Tab **Import** nhận file `.csv` hoặc `.xlsx`. Bấm **Download template** để lấy file mẫu, hoặc kéo thả file vào ô chọn.

Định dạng CSV gồm các cột: `Subject`, `Question`, `OptionA`, `OptionB`, `OptionC`, `OptionD`, `CorrectOption`, `Explanation`. File mẫu có sẵn trong repo: [`docs/samples/questions-template.csv`](docs/samples/questions-template.csv).

![Màn hình Import](docs/images/06-import.png)

Trước khi ghi, ứng dụng hiển thị bản xem trước và liệt kê mọi lỗi. Nếu còn lỗi, nút **Import** bị vô hiệu hoá và không có gì được ghi vào cơ sở dữ liệu.

### 4. Luyện tập

Từ màn Subjects, bấm **Study** ở môn bạn muốn ôn. Chọn số câu và chế độ lấy câu, rồi bấm **Start**.

![Thiết lập lượt học](docs/images/03-study-setup.png)

Chọn đáp án bằng chuột hoặc phím `1`–`4`, bấm **Check answer** để chốt. Đáp án đúng được tô xanh, sai thì tô đỏ và hiển thị giải thích (nếu có).

![Câu hỏi](docs/images/04-study-question.png)

![Phản hồi sau khi chốt](docs/images/05-study-feedback.png)

Bấm **Next** để sang câu tiếp. Hết lượt, ứng dụng hiện tổng kết tỷ lệ đúng; bấm **Review answers** để xem lại từng câu.

## Dữ liệu và log

| Nội dung | Đường dẫn |
|---|---|
| Cơ sở dữ liệu | `%LocalAppData%\MyStudyApp\study.db` |
| Log | `%LocalAppData%\MyStudyApp\logs\app-<yyyyMMdd>.log` |

Log giữ 7 file gần nhất. Muốn sao lưu, chỉ cần copy file `study.db`.

## Công nghệ

| Thành phần | Lựa chọn |
|---|---|
| Nền tảng | .NET 8 |
| Giao diện | Avalonia UI 11, XAML + MVVM |
| Cơ sở dữ liệu | SQLite qua `Microsoft.Data.Sqlite` |
| Đọc `.xlsx` | ClosedXML |
| Kiểm thử | xUnit + `Avalonia.Headless.XUnit` |

## Cấu trúc project

| Project | Vai trò |
|---|---|
| `MyStudyApp.Core` | Model, quy tắc nghiệp vụ, chọn câu, phiên học |
| `MyStudyApp.Data` | SQLite repository, đọc CSV/Excel |
| `MyStudyApp` | Ứng dụng desktop (views, view models, styles) |
| `MyStudyApp.Core.Tests` | Unit test cho Core và Data |
| `MyStudyApp.Ui.Tests` | Test E2E chạy giao diện thật trên nền headless |
| `MyStudyApp.Automation` | Driver điều khiển giao diện thật, dùng chung cho test và công cụ dev |
| `MyStudyApp.Dev` | Cửa sổ bấm tay để chạy từng kịch bản khi phát triển |

## Kiểm thử

```powershell
dotnet test MyStudyApp.sln
```

55 unit test cho quy tắc nghiệp vụ và tầng dữ liệu, 25 test E2E chạy giao diện thật trên nền headless.

Chi tiết kiến trúc và đặc tả nằm trong [`docs/`](docs/): `SRS.md`, `DataDesign.md`, `UIDesign.md`, `UseCases.md`, `DevApp.md`.

## Giấy phép

[MIT](LICENSE)

## Về việc dùng AI

Phần lớn mã nguồn, tài liệu và cả những dòng chữ trong README này được viết với sự hỗ trợ của AI. Lý do là vì tôi còn đúng 2 tuần để ôn thi cuối kì ._. tự code thì tôi rớt môn mịa rồi

Nếu bạn dùng lại mã nguồn này, hãy tự kiểm chứng những gì quan trọng với bạn.
