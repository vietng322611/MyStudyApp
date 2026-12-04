# Software Requirements Specification (SRS)

- **Loại ứng dụng:** Desktop application
- **Nền tảng mục tiêu:** Windows
- **Chế độ hoạt động:** Hoàn toàn offline
- **Đối tượng sử dụng:** Một người dùng cá nhân
- **Công nghệ:** .NET 8 + Avalonia UI 11 + SQLite
- **Ngôn ngữ giao diện:** Tiếng Anh
- **Ngôn ngữ tài liệu:** Tiếng Việt

---

## 1. Giới thiệu

### 1.1. Mục đích

Tài liệu xác định yêu cầu phần mềm cho một ứng dụng desktop hỗ trợ người dùng tự ôn tập bằng câu hỏi trắc nghiệm. Người dùng tự tạo ngân hàng câu hỏi, tổ chức theo môn học, nhập dữ liệu từ file và luyện tập theo các tập câu hỏi được chọn ngẫu nhiên.

Ứng dụng hướng đến trải nghiệm mở nhanh, thao tác đơn giản và tập trung vào nội dung học. Đây không phải hệ thống tổ chức thi trực tuyến hoặc hệ thống quản lý học tập nhiều người dùng.

### 1.2. Phạm vi sản phẩm

Ứng dụng cho phép người dùng:

- Tạo và quản lý môn học.
- Tạo, chỉnh sửa và xóa câu hỏi trắc nghiệm.
- Khai báo các lựa chọn, đáp án đúng và phần giải thích.
- Nhập câu hỏi từ file Excel hoặc CSV.
- Bắt đầu một lượt ôn tập với mặc định 30 câu.
- Chọn chế độ lấy câu hỏi: random toàn bộ hoặc ưu tiên câu cần ôn.
- Trộn thứ tự câu hỏi và thứ tự đáp án.
- Chọn đáp án và chốt để xem ngay kết quả, đáp án đúng và giải thích.
- Cập nhật trạng thái học tập của câu hỏi ngay sau khi chốt đáp án.
- Xem tổng kết và xem lại các câu trong lượt vừa hoàn thành.

### 1.3. Ngoài phạm vi

Các chức năng sau không thuộc phạm vi phiên bản này:

- Tài khoản, đăng nhập, phân quyền hoặc nhiều người dùng.
- Đồng bộ dữ liệu qua Internet hoặc cloud.
- Backend, API server hoặc dịch vụ trực tuyến.
- Thi có giám sát, khóa trình duyệt hoặc chống gian lận.
- Đồng hồ đếm ngược, giới hạn thời gian hoặc tự động nộp bài.
- Lưu và khôi phục một lượt ôn tập đang dang dở.
- Lưu lịch sử chi tiết của tất cả các lượt ôn tập.
- Chấm điểm tự luận hoặc câu hỏi có nhiều đáp án đúng.
- Học theo thuật toán lặp lại ngắt quãng như Anki/SM-2, trừ khi được bổ sung trong phiên bản sau.

### 1.4. Thuật ngữ

| Thuật ngữ | Ý nghĩa |
|---|---|
| Môn học (Subject) | Nhóm chứa các câu hỏi cùng một môn hoặc chủ đề |
| Câu hỏi (Question) | Nội dung cần người dùng trả lời |
| Lựa chọn (Answer Option) | Một phương án trả lời của câu hỏi |
| Ngân hàng câu hỏi | Toàn bộ câu hỏi thuộc một môn học |
| Lượt ôn tập | Một lần người dùng làm một tập câu hỏi được chọn |
| Trạng thái câu hỏi | Kết quả gần nhất của câu hỏi: Đúng, Sai hoặc Chưa |
| Tập câu hỏi | Các câu được chọn cho một lượt ôn tập |

### 1.5. Giả định nền tảng kỹ thuật

- Ứng dụng chạy trên Windows 10 (1809+) và Windows 11, kiến trúc x64.
- Một tệp SQLite duy nhất, không có server cơ sở dữ liệu.
- Không cần quyền quản trị để cài đặt hoặc chạy; dữ liệu nằm trong profile người dùng.
- Cập nhật phiên bản sau bằng cách thay thư mục publish; dữ liệu trong `%LocalAppData%` được giữ nguyên.

---

## 2. Tổng quan sản phẩm

### 2.1. Người dùng

Phiên bản đầu tiên chỉ phục vụ một người dùng cá nhân trên một thiết bị. Không cần quy trình đăng ký hoặc đăng nhập.

### 2.2. Môi trường vận hành

- Ứng dụng được cài đặt và chạy trực tiếp trên máy tính.
- Dữ liệu được lưu cục bộ.
- Sau khi cài đặt, các chức năng chính không yêu cầu Internet.
- Đóng ứng dụng không làm mất dữ liệu đã được ghi vào cơ sở dữ liệu.
- Không yêu cầu lưu trạng thái màn hình hoặc khôi phục lượt ôn tập đang diễn ra.

### 2.3. Giả định và ràng buộc

- Mỗi câu hỏi thuộc đúng một môn học.
- Mỗi câu hỏi có một đáp án đúng.
- Mỗi câu hỏi có đúng 4 lựa chọn A/B/C/D.
- Nội dung giải thích do người dùng cung cấp; giải thích có thể để trống.
- Mặc định mỗi lượt ôn tập lấy 30 câu.
- Nếu môn học có ít hơn 30 câu phù hợp, ứng dụng lấy toàn bộ số câu phù hợp.
- Người dùng có thể thay đổi số lượng câu cho một lượt.
- Trạng thái câu hỏi phản ánh lần trả lời gần nhất, không phải tỷ lệ đúng tích lũy.

### 2.4. Công nghệ triển khai

| Hạng mục | Lựa chọn |
|---|---|
| Runtime | .NET 8 (LTS) |
| UI | Avalonia UI 11 (XAML + MVVM) |
| Ngôn ngữ lập trình | C# |
| Database | SQLite (file cục bộ) |
| Truy cập dữ liệu | `Microsoft.Data.Sqlite` + SQL thuần |
| Đọc Excel | ClosedXML (chỉ đọc `.xlsx`) |
| Đọc CSV | Parser nội bộ theo RFC 4180 |
| Đóng gói | `dotnet publish -r win-x64 --self-contained` (thư mục tự chứa, không cần cài runtime) |

Lý do chọn Avalonia thay vì MAUI: Avalonia chỉ phụ thuộc .NET runtime, không cần Windows App SDK, không cần MSIX packaging; dung lượng publish và thời gian khởi động nhỏ hơn. MAUI trên Windows kéo theo Windows App SDK cùng workload nặng hơn đáng kể. Với một ứng dụng desktop offline, một người dùng, Avalonia là lựa chọn nhẹ hơn.

Kiến trúc: MVVM đơn giản với ba phần tách biệt — View (XAML), ViewModel (trạng thái màn hình), Service/Repository (nghiệp vụ + SQLite). Không dùng DI container; service được khởi tạo thủ công trong `App`.

#### Cấu trúc project

```text
MyStudyApp.sln
src/
  MyStudyApp/                  # Avalonia app: App.axaml, Views, ViewModels
  MyStudyApp.Core/             # Models, business rules, session runner (không phụ thuộc UI)
  MyStudyApp.Data/             # SQLite repositories, migrations, CSV/XLSX importers
  MyStudyApp.Core.Tests/       # xUnit tests cho random, scoring, import validation
```

- `MyStudyApp.Core` không tham chiếu Avalonia; nhờ vậy quy tắc chọn câu, chấm đáp án và chuyển trạng thái test được độc lập.
- `MyStudyApp.Data` nhận connection string từ app; không tự đọc registry hay biến môi trường.
- Lần chạy đầu tiên: tạo thư mục `%LocalAppData%\MyStudyApp` nếu chưa có, tạo `study.db`, chạy migration tới `user_version` hiện tại.
- Không dùng reflection-based DI, không dùng MediatR/AutoMapper. ViewModel gọi thẳng service.

#### Ghi log

- Log ghi ra `%LocalAppData%\MyStudyApp\logs\app-<yyyyMMdd>.log`, giữ 7 tệp gần nhất.
- Log lỗi không mong đợi (exception) kèm stack trace. Không log nội dung câu hỏi/đáp án.
- Ngoại lệ không bắt được: hiển thị hộp thoại "Something went wrong" kèm nút **Open log folder**, không tự thoát ứng dụng.

### 2.5. Quy ước giao diện

- Ngôn ngữ giao diện: tiếng Anh. Toàn bộ chuỗi hiển thị tập trung trong một tệp resource để sau này có thể dịch.
- Không có đồng hồ đếm ngược, không có âm thanh, không có hiệu ứng gây áp lực thi cử.
- Màn hình ôn tập hỗ trợ bàn phím: `1`–`4` chọn lựa chọn, `Enter` chốt đáp án, `Enter` lần nữa để sang câu tiếp theo.
- Kích thước cửa sổ tối thiểu 900×600, tôn trọng DPI scaling của Windows.

#### Nhãn hiển thị (Anh — Việt đối chiếu)

Tài liệu dùng thuật ngữ tiếng Việt; giao diện hiển thị tiếng Anh theo bảng dưới.

| Khái niệm trong tài liệu | Nhãn UI |
|---|---|
| Môn học | Subject / Subjects |
| Câu hỏi | Question / Questions |
| Lựa chọn | Option |
| Đúng | Correct |
| Sai | Incorrect |
| Chưa | Unanswered |
| Tổng | Total |
| Lượt ôn tập | Study session |
| Random toàn bộ | Random |
| Ưu tiên ôn tập | Review priority |
| Chốt đáp án | Check answer |
| Câu tiếp theo | Next |
| Tổng kết | Summary |
| Xem lại | Review |
| Nhập từ file | Import |
| Đáp án đúng | Correct answer |
| Giải thích | Explanation |

---

## 3. Yêu cầu chức năng

### FR-01. Quản lý môn học

- Người dùng có thể tạo môn học.
- Người dùng có thể xem danh sách môn học.
- Người dùng có thể đổi tên môn học.
- Người dùng có thể xóa môn học sau khi xác nhận.
- Mỗi môn học hiển thị tối thiểu:
  - Tên môn học.
  - Số câu Đúng.
  - Số câu Sai.
  - Tổng số câu.
- Số câu Chưa không cần hiển thị riêng. Có thể suy ra bằng `Tổng - Đúng - Sai`.
- Khi môn học chưa có câu hỏi, các chỉ số Đúng và Sai bằng 0, Tổng bằng 0.
- Tên môn học không được rỗng, tối đa 200 ký tự, và là duy nhất sau khi trim và bỏ qua hoa thường. Tên trùng bị từ chối kèm thông báo.
- Xóa môn học: hộp thoại xác nhận nêu rõ số câu hỏi sẽ bị xóa cùng môn. Phiên bản này không có hoàn tác.

### FR-02. Quản lý câu hỏi

- Người dùng có thể thêm câu hỏi vào một môn học.
- Người dùng có thể nhập nội dung câu hỏi.
- Người dùng chỉnh sửa nội dung của 4 lựa chọn trả lời A, B, C, D (số lượng cố định trong phiên bản này).
- Người dùng phải xác định chính xác một lựa chọn là đáp án đúng.
- Người dùng có thể nhập lời giải thích cho đáp án.
- Người dùng có thể chỉnh sửa câu hỏi đã tạo.
- Người dùng có thể xóa câu hỏi sau khi xác nhận.
- Ứng dụng phải kiểm tra dữ liệu bắt buộc trước khi lưu.
- Câu hỏi không hợp lệ không được đưa vào tập ôn tập.

#### Quy tắc dữ liệu câu hỏi

- Mỗi câu hỏi có đúng 4 lựa chọn với nhãn cố định A, B, C, D. Không hỗ trợ thêm hoặc bớt lựa chọn trong phiên bản này.
- **Câu hợp lệ** = nội dung câu hỏi không rỗng, cả 4 lựa chọn không rỗng, và đúng một lựa chọn được đánh dấu đúng.
- Câu không hợp lệ không được lưu. Form luôn hiển thị đủ 4 ô lựa chọn; người dùng buộc phải điền đủ trước khi lưu.
- Giới hạn độ dài: nội dung câu hỏi 2000 ký tự, mỗi lựa chọn 1000 ký tự, giải thích 5000 ký tự. Vượt giới hạn bị từ chối khi lưu.
- Khi sửa câu hỏi: nếu lựa chọn đúng bị đổi sang một lựa chọn khác (khác `AnswerOptionId`), xóa `QuestionProgress` của câu đó để câu trở về trạng thái Chưa. Nếu chỉ sửa nội dung câu hỏi, nội dung lựa chọn hoặc giải thích, giữ nguyên trạng thái.
- Danh sách câu hỏi của một môn có ô tìm kiếm: lọc theo nội dung câu hỏi, không phân biệt hoa thường, so khớp chứa.

### FR-03. Nhập dữ liệu từ file

- Người dùng có thể nhập câu hỏi từ CSV.
- Người dùng có thể nhập câu hỏi từ Excel (`.xlsx`).
- Người dùng có thể chọn môn học đích hoặc tạo môn học mới trong quy trình nhập.
- Ứng dụng phải kiểm tra cấu trúc file trước khi ghi dữ liệu.
- Ứng dụng phải thông báo số dòng hợp lệ và không hợp lệ.
- Với dòng không hợp lệ, ứng dụng cần chỉ ra lý do và vị trí dòng tương ứng.
- Người dùng có thể hủy thao tác trước khi xác nhận nhập.
- Không được âm thầm bỏ qua dòng lỗi.
- Chính sách import là **all-or-nothing**: nếu có bất kỳ dòng lỗi nào, không dòng nào được ghi; người dùng sửa file rồi import lại.
- Việc ghi dữ liệu thực hiện trong một transaction duy nhất; lỗi giữa chừng thì rollback toàn bộ.
- Phiên bản này không phát hiện trùng lặp nội dung giữa các lần import: mỗi lần import thành công đều thêm câu mới. Người dùng tự chịu trách nhiệm không import lặp cùng một file.

#### 3.1. Định dạng dữ liệu nhập

Một dòng tương ứng một câu hỏi.

| Cột | Bắt buộc | Mô tả |
|---|---:|---|
| `Question` | Có | Nội dung câu hỏi |
| `OptionA` | Có | Lựa chọn A |
| `OptionB` | Có | Lựa chọn B |
| `OptionC` | Có | Lựa chọn C |
| `OptionD` | Có | Lựa chọn D |
| `CorrectAnswer` | Có | Một trong A, B, C, D |
| `Explanation` | Không | Giải thích đáp án |

- Tên cột phải được xác định rõ trong tài liệu hướng dẫn nhập liệu.
- Không suy đoán đáp án đúng từ nội dung câu hỏi.
- Các dòng có dữ liệu thiếu hoặc đáp án đúng không hợp lệ phải được báo lỗi.
- Nếu cần hỗ trợ số lượng lựa chọn linh hoạt trong tương lai, cần mở rộng định dạng nhập thay vì tự diễn giải các cột hiện tại.

#### 3.2. Quy tắc đọc file

| Hạng mục | Quy định |
|---|---|
| Định dạng hỗ trợ | `.csv`, `.xlsx` |
| Encoding CSV | UTF-8, có hoặc không BOM. File không đọc được theo UTF-8 bị từ chối. |
| Dấu phân cách CSV | Dấu phẩy `,`. Trường chứa dấu phẩy phải đặt trong ngoặc kép theo RFC 4180. |
| Header | Dòng đầu tiên bắt buộc là header. Tên cột không phân biệt hoa thường và được trim khoảng trắng hai đầu. |
| Cột thừa | Được phép bỏ qua. Thiếu cột bắt buộc → lỗi cấp file, dừng ngay. |
| Excel | Đọc sheet đầu tiên; hàng đầu tiên là header; ô công thức lấy giá trị đã tính. |
| Dòng trống | Bỏ qua hoàn toàn, không tính là lỗi. |
| `CorrectAnswer` | Phải là đúng một ký tự `A`, `B`, `C` hoặc `D` (không phân biệt hoa thường, tự trim). Giá trị khác → dòng lỗi. |
| `Explanation` | Được để trống. |
| Giới hạn | Tối đa 10.000 dòng dữ liệu mỗi file. |

- Mỗi lỗi được báo theo dạng `Row N: <lý do>`, với `N` là số dòng thực tế trong file (bắt đầu từ 1, tính cả dòng header).
- Nút **Import** chỉ được bật khi số dòng lỗi bằng 0.
- File mẫu: `docs/samples/questions-template.csv`.

### FR-04. Bắt đầu lượt ôn tập

- Người dùng chọn một môn học để bắt đầu ôn tập.
- Mặc định số câu mỗi lượt là 30.
- Người dùng có thể thay đổi số câu trước khi bắt đầu. Giá trị hợp lệ là số nguyên từ 1 đến 1000.
- Số câu thực tế lấy được: `min(số câu yêu cầu, số câu hợp lệ của môn)`.
- Nếu môn không có câu hợp lệ nào, không cho bắt đầu và hiển thị thông báo.
- Không được xuất hiện trùng một câu hỏi trong cùng lượt.
- Ứng dụng cung cấp hai chế độ:
  1. **Random toàn bộ:** chọn ngẫu nhiên từ toàn bộ câu hỏi hợp lệ của môn.
  2. **Ưu tiên ôn tập:** áp dụng chính sách dưới đây.

Chính sách **Ưu tiên ôn tập**:

1. Gọi `S` = tập câu trạng thái Sai, `U` = tập câu trạng thái Chưa, `C` = tập câu trạng thái Đúng.
2. Trộn ngẫu nhiên `S ∪ U` và lấy tối đa `n` câu (`n` là số câu yêu cầu).
3. Nếu số câu trong `S ∪ U` nhỏ hơn `n`, trộn ngẫu nhiên `C` và bổ sung cho đủ `n`, không vượt quá tổng số câu hiện có.
4. Trong `S ∪ U` không phân biệt thứ tự ưu tiên giữa Sai và Chưa.

Sau khi chọn đủ câu:

- Thứ tự câu hỏi trong tập được trộn ngẫu nhiên.
- Thứ tự các lựa chọn của từng câu cũng được trộn ngẫu nhiên.
- Việc trộn lựa chọn không được làm thay đổi đáp án đúng về mặt ngữ nghĩa.

### FR-05. Làm câu hỏi

- Ứng dụng hiển thị một câu hỏi tại một thời điểm.
- Màn hình hiển thị vị trí hiện tại theo dạng `Câu x / Tổng`.
- Người dùng chọn một lựa chọn trả lời.
- Người dùng phải bấm nút chốt đáp án để xác nhận.
- Không chấm điểm ngay khi người dùng chỉ chọn một lựa chọn.
- Sau khi chốt, ứng dụng hiển thị:
  - Kết quả Đúng hoặc Sai.
  - Đáp án đúng.
  - Giải thích do người dùng cung cấp, nếu có.
- Sau khi chốt, không cho thay đổi câu trả lời của câu đó trong lượt hiện tại.
- Kết quả, đáp án đúng và giải thích hiển thị ngay trên màn hình câu hỏi hiện tại.
- Không tự động chuyển câu. Người dùng bấm **Next** để sang câu tiếp theo.
- Không cho quay lại câu trước trong lượt đang làm. Xem lại chỉ thực hiện ở màn hình tổng kết (FR-08).
- Nếu ghi trạng thái xuống cơ sở dữ liệu thất bại: hiển thị lỗi, giữ nguyên màn hình và không cho chuyển câu.
- Với câu cuối cùng: sau khi chốt và ghi thành công, nút **Next** chuyển sang màn hình tổng kết (FR-07).
- Không cần đồng hồ đếm ngược.
- Không cần tự động nộp bài.

### FR-06. Cập nhật tiến trình

- Tiến trình được cập nhật ngay sau khi người dùng chốt mỗi câu.
- Mỗi câu hỏi có một trạng thái hiện tại trong ba trạng thái:
  - `Unanswered` (Chưa).
  - `Correct` (Đúng).
  - `Incorrect` (Sai).
- Trạng thái phản ánh kết quả của lần trả lời gần nhất.
- Quy tắc chuyển trạng thái:
  - Chưa + trả lời đúng → Đúng.
  - Chưa + trả lời sai → Sai.
  - Sai + trả lời đúng → Đúng.
  - Đúng + trả lời sai → Sai.
  - Đúng + trả lời đúng → Đúng.
  - Sai + trả lời sai → Sai.
- Việc cập nhật trạng thái phải được ghi vào cơ sở dữ liệu trước khi chuyển sang câu tiếp theo.
- Không cần lưu toàn bộ lịch sử các lần trả lời trong phiên bản này.
- Việc đóng ứng dụng sau khi một câu đã được chốt không được làm mất cập nhật của câu đó.

### FR-07. Tổng kết lượt ôn tập

Khi hoàn thành tất cả câu hỏi trong tập, ứng dụng hiển thị màn hình tổng kết gồm:

- Số câu trong lượt.
- Số câu trả lời đúng trong lượt.
- Số câu trả lời sai trong lượt.
- Tỷ lệ đúng của lượt: hiển thị dạng phần trăm, làm tròn 1 chữ số thập phân — `round(correct / total * 100, 1)` kèm `%` (ví dụ `66.7%`).
- Hành động xem lại các câu hỏi trong lượt.
- Hành động quay về danh sách môn học.

Các số liệu trong tổng kết là kết quả của lượt hiện tại, không phải thống kê tích lũy của môn học.

### FR-08. Xem lại câu hỏi

- Người dùng có thể xem lại các câu thuộc lượt vừa hoàn thành.
- Màn hình xem lại gồm danh sách câu theo đúng thứ tự đã làm, mỗi dòng ghi số thứ tự và dấu Đúng/Sai.
- Có bộ lọc ba lựa chọn: **All**, **Incorrect only**, **Correct only**.
- Chọn một câu trong danh sách để xem chi tiết; mỗi câu hiển thị câu hỏi, lựa chọn đã chọn, đáp án đúng và giải thích.
- Cần phân biệt rõ câu người dùng trả lời đúng và câu trả lời sai (màu sắc và nhãn chữ, không chỉ dựa vào màu).
- Việc xem lại không làm thay đổi trạng thái câu hỏi.
- Không yêu cầu lưu lịch sử các lượt cũ sau khi thoát khỏi lượt hiện tại hoặc đóng ứng dụng.

### FR-09. Thống kê môn học

- Dashboard hiển thị ba chỉ số:
  - **Đúng:** số câu có trạng thái hiện tại là Đúng.
  - **Sai:** số câu có trạng thái hiện tại là Sai.
  - **Tổng:** tổng số câu hỏi thuộc môn.
- Số câu Chưa được tính ngầm: `Tổng - Đúng - Sai`.
- Mỗi câu chỉ đóng góp tối đa một đơn vị vào một trạng thái tại một thời điểm.
- Thống kê không phải tổng số lượt trả lời.
- Sau khi trạng thái của câu thay đổi, thống kê phải phản ánh trạng thái mới.

---

## 4. Yêu cầu phi chức năng

### NFR-01. Offline-first

- Các chức năng quản lý môn học, câu hỏi, nhập file, ôn tập và thống kê phải hoạt động không cần Internet.
- Không phụ thuộc dịch vụ backend hoặc tài khoản trực tuyến.

### NFR-02. Hiệu năng

- Khởi động tới màn hình danh sách môn học ≤ 2 giây trên máy SSD thông thường.
- Với 10.000 câu hỏi trong một môn: cuộn danh sách mượt, ô tìm kiếm trả kết quả ≤ 300 ms (lọc ở tầng service, không lọc từng item trong UI).
- Chọn câu cho một lượt 30 câu từ 10.000 câu ≤ 200 ms.
- Mỗi thao tác ghi (lưu câu hỏi, chốt đáp án) là một transaction ngắn, không mở transaction dài xuyên màn hình.
- Việc random tập câu hỏi không được tạo bản ghi trùng trong một lượt.

### NFR-03. Tính toàn vẹn dữ liệu

- Dữ liệu câu hỏi và lựa chọn phải có quan hệ nhất quán.
- Một câu hỏi không được có nhiều hơn một đáp án đúng.
- Việc xóa môn học phải xóa cascade các câu hỏi trực thuộc, các lựa chọn và trạng thái liên quan.
- Việc nhập file sử dụng một transaction all-or-nothing.
- Tiến trình phải được lưu ngay sau khi chốt câu hỏi.

### NFR-04. Khả năng sử dụng

- Các thao tác chính phải dễ nhận biết và ít bước.
- Màn hình ôn tập phải ưu tiên nội dung câu hỏi và lựa chọn.
- Không sử dụng các yếu tố gây áp lực thi cử như đồng hồ đếm ngược.
- Trạng thái Đúng/Sai và đáp án đúng phải dễ phân biệt.

### NFR-05. Khả năng bảo trì

- Tách biệt giao diện, quy tắc nghiệp vụ và truy cập dữ liệu ở mức phù hợp.
- Không tạo nhiều tầng hoặc abstraction không cần thiết cho ứng dụng cá nhân nhỏ.
- Quy tắc random, chấm đáp án, cập nhật trạng thái và validate import nằm trong `MyStudyApp.Core` và có unit test (xUnit).
- Mỗi test chỉ kiểm tra một quy tắc, không dựng UI, không đụng tới file thật (dùng SQLite in-memory hoặc tệp tạm đã xóa sau test).

### NFR-06. An toàn dữ liệu cục bộ

- Dữ liệu được lưu trong cơ sở dữ liệu cục bộ tại `%LocalAppData%\MyStudyApp\study.db`.
- Ứng dụng không gửi nội dung câu hỏi hoặc kết quả học tập ra ngoài.
- Menu Settings có hai mục: **Open data folder** (mở thư mục chứa DB) và **Backup now** (sao tệp DB thành `study-<yyyyMMdd-HHmmss>.db` trong cùng thư mục).

### NFR-07. Xử lý lỗi

- Lỗi dự kiến (validate, trùng tên, file sai định dạng, ghi DB thất bại) phải hiển thị thông báo tiếng Anh rõ ràng, nêu nguyên nhân, không chỉ hiện mã lỗi.
- Không dùng hộp thoại chung chung kiểu "Error occurred" cho lỗi validate; chỉ rõ trường/dòng bị sai.
- Lỗi không mong đợi được ghi log và hiển thị một hộp thoại duy nhất, không làm ứng dụng treo.
- Không nuốt exception im lặng; mọi `catch` phải log hoặc hiển thị thông báo.
- Trước khi ghi DB, không cập nhật UI như thể đã thành công.

---

## 5. Quy tắc nghiệp vụ

| ID | Quy tắc |
|---|---|
| BR-01 | Một câu hỏi thuộc một môn học |
| BR-02 | Một câu hỏi có đúng một đáp án đúng |
| BR-03 | Một câu hỏi có trạng thái Chưa, Đúng hoặc Sai |
| BR-04 | Trạng thái phản ánh lần trả lời gần nhất |
| BR-05 | Mặc định một lượt lấy 30 câu |
| BR-06 | Một câu không xuất hiện hai lần trong cùng lượt |
| BR-07 | Thứ tự lựa chọn được trộn ngẫu nhiên; lựa chọn mang nội dung đúng vẫn được đánh dấu đúng sau khi trộn |
| BR-08 | Chỉ chấm điểm khi người dùng bấm chốt |
| BR-09 | Trạng thái được lưu ngay sau khi chốt |
| BR-10 | Thống kê môn học đếm số câu theo trạng thái hiện tại, không đếm số lượt trả lời |
| BR-11 | Tổng số câu bằng số câu hỏi thuộc môn, không phụ thuộc trạng thái |
| BR-12 | Số câu Chưa = Tổng - Đúng - Sai |
| BR-13 | Không lưu session đang làm dở |
| BR-14 | Không lưu lịch sử chi tiết các lượt ôn tập trong phiên bản đầu |
| BR-15 | Mỗi câu hỏi có đúng 4 lựa chọn A–D; câu hợp lệ phải có đủ 4 lựa chọn không rỗng và đúng một lựa chọn đúng |
| BR-16 | Import là all-or-nothing: có bất kỳ dòng lỗi thì không ghi dòng nào |
| BR-17 | Đổi lựa chọn đúng của câu hỏi sẽ đưa câu đó về trạng thái Chưa |

---

## 6. Tiêu chí nghiệm thu tổng quát

- [ ] Có thể tạo môn học và quản lý câu hỏi.
- [ ] Có thể nhập dữ liệu hợp lệ từ CSV và Excel.
- [ ] Dòng dữ liệu lỗi được chỉ rõ, không bị âm thầm bỏ qua.
- [ ] Bắt đầu lượt ôn tập mặc định lấy 30 câu.
- [ ] Có thể chọn chế độ random toàn bộ hoặc ưu tiên ôn tập.
- [ ] Câu hỏi không bị lặp trong cùng lượt.
- [ ] Lựa chọn được trộn mà đáp án đúng vẫn chính xác.
- [ ] Chỉ chấm khi bấm chốt.
- [ ] Sau khi chốt hiển thị đúng/sai, đáp án đúng và giải thích.
- [ ] Tiến trình được lưu ngay sau khi chốt.
- [ ] Trạng thái câu thay đổi theo lần trả lời gần nhất.
- [ ] Dashboard chỉ hiển thị Đúng, Sai và Tổng.
- [ ] Tên môn học trùng (không phân biệt hoa thường) bị từ chối.
- [ ] Chỉnh sửa câu hỏi không thể lưu khi thiếu lựa chọn hoặc có nhiều hơn một đáp án đúng.
- [ ] File import có ít nhất một dòng lỗi thì không dòng nào được ghi vào database.
- [ ] Số câu nhập ngoài khoảng 1–1000 bị từ chối kèm thông báo.
- [ ] Ứng dụng khởi động được trên máy chưa cài .NET runtime (bản publish self-contained).
- [ ] Màn hình tổng kết và xem lại hoạt động đúng, có bộ lọc All/Incorrect only/Correct only.
- [ ] Các chức năng chính hoạt động khi máy không có Internet.
