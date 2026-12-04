# Use Case Specification
## Offline Study App

- **Phiên bản:** 1.0
- **Actor chính:** Người dùng cá nhân
- **Phạm vi hệ thống:** Ứng dụng desktop offline
- **Công nghệ:** .NET 8 + Avalonia UI 11 + SQLite
- **Ngôn ngữ giao diện:** Tiếng Anh

---

## 1. Actor

### ACT-01: Người dùng

Người sử dụng duy nhất của ứng dụng. Người dùng tự quản lý môn học, nhập câu hỏi, luyện tập và xem tiến trình.

Không có actor quản trị, giảng viên hoặc người dùng trực tuyến riêng biệt.

---

## 2. Danh sách Use Case

| ID | Use Case | Mô tả |
|---|---|---|
| UC-01 | Quản lý môn học | Tạo, sửa, xóa và xem môn học |
| UC-02 | Quản lý câu hỏi | Tạo, sửa, xóa câu hỏi và các lựa chọn |
| UC-03 | Nhập câu hỏi từ file | Import câu hỏi từ CSV hoặc Excel |
| UC-04 | Bắt đầu ôn tập | Chọn môn, số lượng và chế độ lấy câu hỏi |
| UC-05 | Trả lời câu hỏi | Chọn đáp án và chốt câu trả lời |
| UC-06 | Xem tổng kết | Xem kết quả sau khi hoàn thành tập câu hỏi |
| UC-07 | Xem lại câu hỏi | Xem câu đã làm, đáp án và giải thích |

---

## 3. Use Case Diagram

```plantuml
@startuml
left to right direction

actor "Người dùng" as User

rectangle "Offline Study App" {
  usecase "UC-01\nQuản lý môn học" as UC01
  usecase "UC-02\nQuản lý câu hỏi" as UC02
  usecase "UC-03\nNhập câu hỏi từ file" as UC03
  usecase "UC-04\nBắt đầu ôn tập" as UC04
  usecase "UC-05\nTrả lời câu hỏi" as UC05
  usecase "UC-06\nXem tổng kết" as UC06
  usecase "UC-07\nXem lại câu hỏi" as UC07
}

User --> UC01
User --> UC02
User --> UC03
User --> UC04
User --> UC05
User --> UC06
User --> UC07

UC04 --> UC05 : <<include>>
UC05 --> UC06 : luồng tiếp theo khi hết câu
UC06 --> UC07 : hành động từ màn hình tổng kết
@enduml
```

Ghi chú:
- `UC-04` khởi tạo tập câu hỏi và dẫn đến quá trình trả lời.
- `UC-06` chỉ xuất hiện khi hoàn thành toàn bộ câu trong lượt.
- `UC-07` được thực hiện từ màn hình tổng kết.
- Quản lý môn học, quản lý câu hỏi và nhập file là các chức năng độc lập.
- Ba use case là luồng tiếp theo của nhau, không phải quan hệ `extend`; `extend` chỉ dành cho hành vi tùy chọn chèn vào luồng chính.

---

## 4. Đặc tả Use Case

### UC-01: Quản lý môn học

**Mục tiêu:** Cho phép người dùng tổ chức ngân hàng câu hỏi theo môn học.

**Actor:** Người dùng.

**Tiền điều kiện:** Ứng dụng đã mở.

**Hậu điều kiện:** Thông tin môn học được lưu hoặc cập nhật trong cơ sở dữ liệu.

**Luồng chính:**

1. Người dùng mở màn hình danh sách môn học.
2. Hệ thống hiển thị các môn học hiện có.
3. Hệ thống hiển thị số câu Đúng, Sai và Tổng của từng môn.
4. Người dùng chọn tạo môn học mới.
5. Hệ thống yêu cầu nhập tên môn học.
6. Người dùng xác nhận.
7. Hệ thống kiểm tra dữ liệu.
8. Hệ thống lưu môn học và cập nhật danh sách.

**Luồng thay thế:**

- A1. Người dùng chọn sửa môn học: hệ thống hiển thị thông tin hiện tại, người dùng cập nhật và lưu.
- A2. Người dùng chọn xóa môn học: hệ thống yêu cầu xác nhận. Nếu môn có câu hỏi, hộp thoại nêu rõ số câu hỏi sẽ bị xóa cùng. Phiên bản này không có hoàn tác.
- A3. Tên môn học rỗng hoặc trùng với môn đã có (không phân biệt hoa thường): hệ thống thông báo và yêu cầu sửa.

### UC-02: Quản lý câu hỏi

**Mục tiêu:** Cho phép người dùng tạo và duy trì ngân hàng câu hỏi.

**Actor:** Người dùng.

**Tiền điều kiện:** Đã có môn học.

**Hậu điều kiện:** Câu hỏi và các lựa chọn được lưu trong cơ sở dữ liệu.

**Luồng chính:**

1. Người dùng mở một môn học.
2. Người dùng chọn thêm câu hỏi.
3. Hệ thống hiển thị biểu mẫu câu hỏi.
4. Người dùng nhập nội dung câu hỏi.
5. Người dùng nhập các lựa chọn trả lời.
6. Người dùng đánh dấu một lựa chọn là đáp án đúng.
7. Người dùng nhập giải thích nếu cần.
8. Người dùng lưu câu hỏi.
9. Hệ thống kiểm tra dữ liệu.
10. Hệ thống lưu câu hỏi và cập nhật tổng số câu của môn.

**Luồng thay thế:**

- A1. Người dùng sửa câu hỏi: hệ thống tải dữ liệu hiện tại và cho phép cập nhật. Nếu đổi lựa chọn đúng sang lựa chọn khác, trạng thái của câu trở về Chưa.
- A2. Người dùng xóa câu hỏi: hệ thống yêu cầu xác nhận và nêu rõ câu hỏi cùng các lựa chọn sẽ bị xóa.
- A3. Thiếu nội dung, thiếu bất kỳ lựa chọn nào trong 4 lựa chọn, hoặc không có đúng một đáp án đúng: hệ thống không lưu và chỉ rõ trường cần bổ sung.
- A4. Người dùng hủy thao tác: dữ liệu chưa lưu bị bỏ.

**Quy tắc dữ liệu:** mỗi câu hỏi có đúng 4 lựa chọn A–D. Câu chỉ được lưu khi cả 4 lựa chọn không rỗng và đúng một lựa chọn được đánh dấu đúng.

### UC-03: Nhập câu hỏi từ file

**Mục tiêu:** Nhập nhiều câu hỏi từ file CSV hoặc Excel.

**Actor:** Người dùng.

**Tiền điều kiện:** Có môn học đích hoặc người dùng có thể tạo môn học mới.

**Hậu điều kiện:** Khi file hoàn toàn hợp lệ và người dùng xác nhận, toàn bộ câu hỏi trong file được nhập vào môn đích. Khi có bất kỳ dòng lỗi, không dữ liệu nào được ghi.

**Luồng chính:**

1. Người dùng chọn chức năng nhập file.
2. Người dùng chọn file CSV hoặc XLSX.
3. Hệ thống đọc file và kiểm tra cấu trúc cột.
4. Hệ thống kiểm tra từng dòng.
5. Hệ thống hiển thị bản xem trước, số dòng hợp lệ và số dòng lỗi kèm lý do.
6. Người dùng chọn môn học đích.
7. Người dùng xác nhận nhập (chỉ khả dụng khi không còn dòng lỗi).
8. Hệ thống ghi toàn bộ câu hỏi trong file theo một transaction.
9. Hệ thống thông báo kết quả nhập.

**Luồng thay thế:**

- A1. File không đúng định dạng hoặc không đọc được: hệ thống thông báo và dừng.
- A2. Thiếu cột bắt buộc: hệ thống thông báo tên cột còn thiếu và dừng.
- A3. Có dòng không hợp lệ: hệ thống hiển thị số dòng và lý do lỗi. Theo chính sách all-or-nothing, nút **Import** bị vô hiệu hóa cho đến khi toàn bộ dòng đều hợp lệ.
- A4. Người dùng hủy trước khi xác nhận: không có dữ liệu mới được ghi.
- A5. Lỗi trong quá trình ghi: transaction được rollback để tránh dữ liệu nhập dở dang.

**Quy tắc đọc file:** CSV là UTF-8 (có/không BOM), phân cách bằng dấu phẩy, theo RFC 4180. Excel đọc sheet đầu tiên. Header ở dòng đầu, tên cột không phân biệt hoa thường, được trim. Dòng trống bị bỏ qua. Tối đa 10.000 dòng dữ liệu.

**Quy tắc nội dung:** `CorrectAnswer` phải là đúng một ký tự A, B, C hoặc D. Cả 4 lựa chọn phải không rỗng. File import không phát hiện trùng lặp nội dung với dữ liệu đã có; mỗi lần import thành công đều thêm câu mới.

### UC-04: Bắt đầu ôn tập

**Mục tiêu:** Tạo một tập câu hỏi ngẫu nhiên để người dùng luyện tập.

**Actor:** Người dùng.

**Tiền điều kiện:** Môn học có ít nhất một câu hỏi hợp lệ.

**Hậu điều kiện:** Một tập câu hỏi không trùng lặp được tạo trong bộ nhớ cho lượt hiện tại.

**Luồng chính:**

1. Người dùng chọn môn học.
2. Hệ thống hiển thị cấu hình lượt ôn tập.
3. Hệ thống đặt số lượng mặc định là 30. Số lượng hợp lệ là số nguyên từ 1 đến 1000.
4. Người dùng chọn chế độ:
   - Random toàn bộ: chọn ngẫu nhiên từ mọi câu hỏi hợp lệ của môn.
   - Ưu tiên ôn tập: trộn ngẫu nhiên tập câu Sai ∪ Chưa và lấy trước; nếu thiếu mới bổ sung ngẫu nhiên từ câu Đúng. Trong tập Sai ∪ Chưa không phân biệt ưu tiên giữa hai trạng thái.
5. Người dùng có thể thay đổi số lượng câu.
6. Người dùng bắt đầu.
7. Hệ thống lấy số câu phù hợp, tối đa bằng số lượng yêu cầu.
8. Hệ thống trộn thứ tự câu hỏi.
9. Hệ thống trộn thứ tự lựa chọn trong từng câu.
10. Hệ thống hiển thị câu đầu tiên.

**Luồng thay thế:**

- A1. Môn học không có câu hỏi hợp lệ: hệ thống thông báo và không bắt đầu.
- A2. Số câu yêu cầu lớn hơn số câu phù hợp: hệ thống lấy toàn bộ số câu phù hợp.
- A3. Người dùng hủy: quay lại màn hình môn học.
- A4. Chế độ ưu tiên không đủ câu Sai/Chưa: hệ thống bổ sung ngẫu nhiên từ nhóm câu Đúng để đủ số lượng nếu có.
- A5. Số câu nhập ngoài khoảng 1–1000 hoặc không phải số nguyên: hệ thống thông báo và không bắt đầu.

### UC-05: Trả lời câu hỏi

**Mục tiêu:** Ghi nhận câu trả lời và phản hồi ngay cho người dùng.

**Actor:** Người dùng.

**Tiền điều kiện:** Một lượt ôn tập đang diễn ra và câu hỏi hiện tại chưa được chốt.

**Hậu điều kiện:**
- Kết quả câu trả lời được xác định.
- Trạng thái hiện tại của câu hỏi được cập nhật và lưu.
- Người dùng nhìn thấy phản hồi đúng/sai và giải thích.

**Luồng chính:**

1. Hệ thống hiển thị câu hỏi và các lựa chọn.
2. Người dùng chọn một lựa chọn.
3. Hệ thống ghi nhận lựa chọn tạm thời trên giao diện.
4. Người dùng bấm Chốt đáp án.
5. Hệ thống so sánh lựa chọn với đáp án đúng.
6. Hệ thống cập nhật trạng thái câu hỏi thành Đúng hoặc Sai.
7. Hệ thống lưu trạng thái vào cơ sở dữ liệu.
8. Hệ thống hiển thị kết quả đúng/sai, đáp án đúng và giải thích trên cùng màn hình câu hỏi.
9. Người dùng đọc kết quả rồi bấm **Next** để sang câu tiếp theo.
10. Lặp lại cho đến khi hoàn thành tập câu hỏi.

**Luồng thay thế:**

- A1. Người dùng chưa chọn đáp án nhưng bấm chốt: hệ thống yêu cầu chọn đáp án trước.
- A2. Người dùng chưa chốt: trạng thái học tập không thay đổi.
- A3. Lưu dữ liệu thất bại: hệ thống thông báo lỗi, giữ nguyên màn hình và không cho chuyển câu, không được giả định rằng tiến trình đã được lưu.
- A4. Câu hiện tại là câu cuối: sau khi chốt và ghi dữ liệu thành công, nút **Next** dẫn sang màn hình tổng kết (UC-06).
- A5. Người dùng đóng ứng dụng giữa lượt: không khôi phục lượt đang làm; các trạng thái đã lưu trước đó vẫn được giữ.
- A6. Người dùng cố quay lại câu trước: không được phép trong lượt đang làm; xem lại chỉ có từ màn hình tổng kết.

### UC-06: Xem tổng kết

**Mục tiêu:** Hiển thị kết quả của lượt ôn tập vừa hoàn thành.

**Actor:** Người dùng.

**Tiền điều kiện:** Tất cả câu hỏi trong tập hiện tại đã được chốt.

**Hậu điều kiện:** Người dùng có thể xem lại câu hỏi hoặc quay về danh sách môn học.

**Luồng chính:**

1. Hệ thống tổng hợp kết quả của tập hiện tại.
2. Hệ thống hiển thị tổng số câu, số đúng, số sai và tỷ lệ đúng (phần trăm, làm tròn 1 chữ số thập phân).
3. Người dùng chọn xem lại câu hỏi hoặc quay về danh sách môn học.

**Luồng thay thế:**

- A1. Người dùng chọn xem lại: thực hiện UC-07.
- A2. Người dùng quay về danh sách môn: kết thúc lượt hiện tại.

### UC-07: Xem lại câu hỏi

**Mục tiêu:** Cho phép người dùng rà soát câu trả lời trong lượt vừa hoàn thành.

**Actor:** Người dùng.

**Tiền điều kiện:** Lượt ôn tập vừa hoàn thành vẫn còn dữ liệu trong bộ nhớ.

**Hậu điều kiện:** Không thay đổi tiến trình học tập.

**Luồng chính:**

1. Người dùng mở chức năng xem lại từ màn hình tổng kết.
2. Hệ thống hiển thị danh sách câu theo đúng thứ tự đã làm, mỗi dòng có số thứ tự và dấu Đúng/Sai.
3. Hệ thống cung cấp bộ lọc **All / Incorrect only / Correct only**.
4. Người dùng chọn một câu.
5. Hệ thống hiển thị câu hỏi, lựa chọn đã chọn, đáp án đúng và giải thích.
6. Người dùng điều hướng sang câu khác hoặc quay lại tổng kết.

**Luồng thay thế:**

- A1. Người dùng quay lại tổng kết: hệ thống hiển thị lại kết quả lượt.
- A2. Người dùng đóng ứng dụng: dữ liệu xem lại của lượt hiện tại không được bảo đảm lưu sau khi đóng, theo phạm vi phiên bản này.

---

## 5. Quy tắc trạng thái câu hỏi

Trạng thái được xác định theo kết quả gần nhất:

| Trạng thái trước | Kết quả mới | Trạng thái sau |
|---|---|---|
| Chưa | Đúng | Đúng |
| Chưa | Sai | Sai |
| Sai | Đúng | Đúng |
| Sai | Sai | Sai |
| Đúng | Đúng | Đúng |
| Đúng | Sai | Sai |

Thống kê môn học:

- `CorrectCount`: số câu hiện có trạng thái Đúng.
- `IncorrectCount`: số câu hiện có trạng thái Sai.
- `TotalCount`: tổng số câu thuộc môn.
- `UnansweredCount` chỉ là giá trị suy ra: `TotalCount - CorrectCount - IncorrectCount`.

---

## 6. Ghi chú triển khai

- Công nghệ: .NET 8 + Avalonia UI 11 (XAML, MVVM), SQLite qua `Microsoft.Data.Sqlite`, ClosedXML cho `.xlsx`.
- Lượt ôn tập hiện tại được giữ trong bộ nhớ ứng dụng.
- Không tạo bảng lưu session hoặc lịch sử lượt làm nếu chưa có yêu cầu mới.
- Trạng thái tiến trình phải được ghi ngay sau khi chốt câu.
- Cần giữ ánh xạ giữa lựa chọn đã trộn trên giao diện và lựa chọn gốc trong dữ liệu để chấm đúng.
- Toàn bộ chuỗi hiển thị dùng tiếng Anh, tập trung trong một tệp resource.
