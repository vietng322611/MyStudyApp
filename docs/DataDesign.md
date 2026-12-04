# Data Design
## Offline Study App

- **Phiên bản:** 1.0
- **Cơ sở dữ liệu:** SQLite (một tệp cục bộ)
- **Công nghệ:** .NET 8 + Avalonia UI 11, truy cập dữ liệu qua `Microsoft.Data.Sqlite`
- **Vị trí dữ liệu:** `%LocalAppData%\MyStudyApp\study.db`
- **Phạm vi:** Lưu môn học, ngân hàng câu hỏi và trạng thái học tập hiện tại

---

## 1. Nguyên tắc thiết kế dữ liệu

1. Dữ liệu được lưu cục bộ trong SQLite.
2. Mỗi câu hỏi thuộc một môn học.
3. Mỗi câu hỏi có đúng 4 lựa chọn A–D và đúng một lựa chọn đúng.
4. Giải thích thuộc về câu hỏi.
5. Tiến trình được lưu ở cấp câu hỏi, phản ánh kết quả gần nhất.
6. Không lưu session ôn tập hoặc lịch sử chi tiết từng lần trả lời trong phiên bản đầu.
7. Thống kê môn học được tính từ câu hỏi và trạng thái hiện tại, không cần lưu các bộ đếm trùng lặp.
8. Mỗi câu hỏi luôn có đúng 4 lựa chọn với `DisplayOrder` cố định 1–4 (nhãn A–D).
9. Mọi mốc thời gian lưu dạng UTC theo ISO 8601 (`yyyy-MM-ddTHH:mm:ss.fffZ`). Hiển thị theo giờ địa phương khi cần.

---

## 2. ERD

```mermaid
erDiagram
    SUBJECT ||--o{ QUESTION : contains
    QUESTION ||--|{ ANSWER_OPTION : has_4_options
    QUESTION ||--o| QUESTION_PROGRESS : tracks

    SUBJECT {
        int SubjectId PK
        string Name
        datetime CreatedAt
        datetime UpdatedAt
    }

    QUESTION {
        int QuestionId PK
        int SubjectId FK
        string Content
        string Explanation
        datetime CreatedAt
        datetime UpdatedAt
    }

    ANSWER_OPTION {
        int AnswerOptionId PK
        int QuestionId FK
        string Content
        boolean IsCorrect
        int DisplayOrder
    }

    QUESTION_PROGRESS {
        int QuestionId PK,FK
        string Status
        datetime LastAnsweredAt
    }
```

`QUESTION_PROGRESS` có thể không có bản ghi cho câu hỏi chưa từng được trả lời. Khi đó trạng thái mặc định được hiểu là `Unanswered`.

---

## 3. Entity definitions

### 3.1. Subject

Đại diện cho một môn học hoặc nhóm chủ đề.

| Thuộc tính | Kiểu SQLite | Ràng buộc | Mô tả |
|---|---|---|---|
| `SubjectId` | INTEGER | PK, AUTOINCREMENT | Định danh môn học |
| `Name` | TEXT | NOT NULL | Tên môn học |
| `CreatedAt` | TEXT | NOT NULL | Thời điểm tạo |
| `UpdatedAt` | TEXT | NOT NULL | Thời điểm cập nhật |

Quy tắc:

- Tên môn học không được rỗng và dài tối đa 200 ký tự.
- Có unique constraint không phân biệt hoa thường trên tên môn (sau khi trim) để tránh tạo môn trùng.
- Không lưu các chỉ số Đúng/Sai/Tổng trực tiếp trong Subject vì đây là dữ liệu có thể tính từ Question và QuestionProgress.

### 3.2. Question

Đại diện cho một câu hỏi trắc nghiệm.

| Thuộc tính | Kiểu SQLite | Ràng buộc | Mô tả |
|---|---|---|---|
| `QuestionId` | INTEGER | PK, AUTOINCREMENT | Định danh câu hỏi |
| `SubjectId` | INTEGER | FK, NOT NULL | Môn học sở hữu câu hỏi |
| `Content` | TEXT | NOT NULL | Nội dung câu hỏi |
| `Explanation` | TEXT | NULL | Giải thích đáp án |
| `CreatedAt` | TEXT | NOT NULL | Thời điểm tạo |
| `UpdatedAt` | TEXT | NOT NULL | Thời điểm cập nhật |

Quy tắc:

- `Content` không được rỗng và dài tối đa 2000 ký tự.
- `Explanation` được phép rỗng, tối đa 5000 ký tự.
- Khi xóa môn học, xóa cascade các Question trực thuộc.
- Khi xóa câu hỏi, xóa cascade các AnswerOption và QuestionProgress liên quan.
- Nếu khi sửa câu hỏi mà lựa chọn đúng bị đổi sang `AnswerOptionId` khác, xóa bản ghi `QuestionProgress` của câu đó (câu trở về `Unanswered`).

### 3.3. AnswerOption

Đại diện cho một lựa chọn trả lời của câu hỏi.

| Thuộc tính | Kiểu SQLite | Ràng buộc | Mô tả |
|---|---|---|---|
| `AnswerOptionId` | INTEGER | PK, AUTOINCREMENT | Định danh lựa chọn |
| `QuestionId` | INTEGER | FK, NOT NULL | Câu hỏi sở hữu lựa chọn |
| `Content` | TEXT | NOT NULL | Nội dung lựa chọn |
| `IsCorrect` | INTEGER | NOT NULL, CHECK IN (0,1) | 1 nếu là đáp án đúng, ngược lại 0 |
| `DisplayOrder` | INTEGER | NOT NULL, CHECK IN (1,2,3,4) | Thứ tự hiển thị gốc, cố định 1–4 ứng với nhãn A–D |

Quy tắc:

- Nội dung lựa chọn không được rỗng và dài tối đa 1000 ký tự.
- Mỗi câu hỏi có đúng 4 lựa chọn, `DisplayOrder` là 1, 2, 3, 4 — không thêm, không bớt trong phiên bản này.
- Mỗi câu hỏi có đúng một lựa chọn `IsCorrect = 1`.
- Ràng buộc "đúng 4 lựa chọn và đúng một `IsCorrect = 1`" được kiểm tra trong application logic, bên trong cùng transaction ghi câu hỏi.
- `DisplayOrder` giữ thứ tự gốc khi người dùng quản lý câu hỏi. Thứ tự random của một lượt không ghi đè giá trị này.
- Unique index `(QuestionId, DisplayOrder)`.

### 3.4. QuestionProgress

Đại diện cho trạng thái học tập hiện tại của một câu hỏi.

| Thuộc tính | Kiểu SQLite | Ràng buộc | Mô tả |
|---|---|---|---|
| `QuestionId` | INTEGER | PK, FK | Câu hỏi được theo dõi |
| `Status` | TEXT | NOT NULL | `Correct` hoặc `Incorrect` |
| `LastAnsweredAt` | TEXT | NOT NULL | Thời điểm trả lời gần nhất |

Quy tắc:

- Không cần tạo bản ghi cho câu chưa từng trả lời.
- Không có bản ghi tương đương trạng thái `Unanswered`.
- `Status` chỉ nhận `Correct` hoặc `Incorrect`; ràng buộc `CHECK (Status IN ('Correct','Incorrect'))`.
- Khi người dùng trả lời lần đầu, tạo bản ghi.
- Khi người dùng trả lời các lần tiếp theo, cập nhật `Status` và `LastAnsweredAt`.
- Không lưu số lần đúng/sai vì yêu cầu hiện tại chỉ cần trạng thái gần nhất.
- Nếu sau này cần thống kê tổng số lần trả lời, cần bổ sung mô hình lịch sử riêng, không suy diễn từ bảng này.

---

## 4. Quan hệ

| Quan hệ | Cardinality | Ý nghĩa |
|---|---|---|
| Subject - Question | 1:N | Một môn có nhiều câu hỏi |
| Question - AnswerOption | 1:N (N = 4) | Mỗi câu có đúng 4 lựa chọn A–D |
| Question - QuestionProgress | 1:0..1 | Một câu có tối đa một bản ghi trạng thái hiện tại |

---

## 5. Cách tính thống kê

Các chỉ số trên dashboard được tính từ dữ liệu hiện tại.

- `CorrectCount`: số Question thuộc Subject có QuestionProgress.Status = `Correct`.
- `IncorrectCount`: số Question thuộc Subject có QuestionProgress.Status = `Incorrect`.
- `TotalCount`: tổng số Question thuộc Subject.
- `UnansweredCount`: `TotalCount - CorrectCount - IncorrectCount`.

Ví dụ:

| Trạng thái | Số câu |
|---|---:|
| Đúng | 60 |
| Sai | 25 |
| Chưa | 15 |
| Tổng | 100 |

Dashboard chỉ cần hiển thị **Đúng: 60, Sai: 25, Tổng: 100**. Số Chưa được suy ra, không cần hiển thị.

### 5.1. SQL tham khảo

```sql
SELECT
    s.SubjectId,
    s.Name,
    COUNT(q.QuestionId) AS TotalCount,
    SUM(CASE WHEN qp.Status = 'Correct' THEN 1 ELSE 0 END) AS CorrectCount,
    SUM(CASE WHEN qp.Status = 'Incorrect' THEN 1 ELSE 0 END) AS IncorrectCount
FROM Subject s
LEFT JOIN Question q ON q.SubjectId = s.SubjectId
LEFT JOIN QuestionProgress qp ON qp.QuestionId = q.QuestionId
GROUP BY s.SubjectId, s.Name;
```

Cần bảo đảm query không nhân bản dòng khi mở rộng mô hình quan hệ.

Ghi chú: `QuestionProgress` là quan hệ 1:0..1 nên `LEFT JOIN` không nhân bản dòng. Câu chưa từng trả lời có `qp.Status` là `NULL`, do đó phải dùng `CASE WHEN ... THEN 1 ELSE 0 END` chứ không dùng `COUNT(qp.Status)`. `SUM` trên tập rỗng trả về `NULL`; khi đọc kết quả, coi `NULL` là `0`.

### 5.2. Truy vấn chọn câu cho lượt ôn tập

**Random toàn bộ** — lấy ngẫu nhiên `n` câu:

```sql
SELECT QuestionId
FROM Question
WHERE SubjectId = @subjectId
ORDER BY RANDOM()
LIMIT @n;
```

**Ưu tiên ôn tập** — lấy ngẫu nhiên từ `Sai ∪ Chưa` trước, thiếu thì bổ sung từ `Đúng`:

```sql
-- Bước 1: nhóm ưu tiên (Sai hoặc Chưa)
SELECT q.QuestionId
FROM Question q
LEFT JOIN QuestionProgress qp ON qp.QuestionId = q.QuestionId
WHERE q.SubjectId = @subjectId
  AND (qp.Status IS NULL OR qp.Status = 'Incorrect')
ORDER BY RANDOM();

-- Bước 2 (chỉ khi bước 1 chưa đủ n): nhóm còn lại
SELECT q.QuestionId
FROM Question q
JOIN QuestionProgress qp ON qp.QuestionId = q.QuestionId
WHERE q.SubjectId = @subjectId
  AND qp.Status = 'Correct'
  AND q.QuestionId NOT IN (@pickedIds)
ORDER BY RANDOM()
LIMIT @remaining;
```

Việc chọn câu làm ở tầng service, không ở tầng UI. Danh sách `QuestionId` trả về được trộn lại một lần nữa trong bộ nhớ để tránh thứ tự nhóm bị lộ (câu Sai/Chưa luôn đứng trước).

### 5.3. Truy vấn lấy câu hỏi của một môn kèm lựa chọn

Để hiển thị câu hỏi và trộn lựa chọn, dùng hai query đơn giản thay vì một query join phức tạp:

```sql
SELECT QuestionId, Content, Explanation
FROM Question
WHERE SubjectId = @subjectId;

SELECT AnswerOptionId, QuestionId, Content, IsCorrect, DisplayOrder
FROM AnswerOption
WHERE QuestionId IN (SELECT QuestionId FROM Question WHERE SubjectId = @subjectId);
```

Ghép ở tầng service theo `QuestionId`. Chỉ tải câu thực sự thuộc lượt ôn tập để tránh đọc toàn bộ ngân hàng câu hỏi khi môn có nhiều câu.

---

## 6. Lưu tiến trình khi trả lời

Khi người dùng chốt một câu:

1. Lấy đáp án đúng của câu hỏi.
2. So sánh với lựa chọn người dùng đã chọn.
3. Xác định trạng thái mới `Correct` hoặc `Incorrect`.
4. Nếu chưa có QuestionProgress, tạo bản ghi.
5. Nếu đã có, cập nhật bản ghi hiện tại.
6. Cập nhật `LastAnsweredAt`.
7. Chỉ hiển thị thao tác tiếp theo sau khi ghi dữ liệu thành công.

Pseudocode:

```text
begin transaction
result    = selectedOption.IsCorrect
newStatus = result ? 'Correct' : 'Incorrect'

upsert QuestionProgress:
    INSERT INTO QuestionProgress (QuestionId, Status, LastAnsweredAt)
    VALUES (@questionId, @newStatus, @now)
    ON CONFLICT (QuestionId) DO UPDATE SET
        Status = excluded.Status,
        LastAnsweredAt = excluded.LastAnsweredAt

commit
```

- Nếu `commit` thất bại: rollback, hiển thị lỗi, không cho chuyển câu và không cập nhật UI như thể đã lưu.
- Chỉ sau khi `commit` thành công mới hiển thị nút **Next** / kết quả cuối lượt.

Không ghi thứ tự câu hỏi random hoặc thứ tự đáp án random vào database.

---

## 7. Dữ liệu trong bộ nhớ của lượt ôn tập

Do không lưu session, các dữ liệu sau chỉ tồn tại trong bộ nhớ khi lượt ôn tập đang chạy:

- Subject được chọn.
- Số câu yêu cầu.
- Chế độ chọn câu.
- Danh sách QuestionId được chọn.
- Thứ tự câu hỏi trong lượt.
- Thứ tự AnswerOptionId đã trộn cho từng câu.
- AnswerOptionId người dùng đã chọn.
- Kết quả đúng/sai của câu trong lượt.
- Vị trí câu hiện tại.

Dữ liệu này cần đủ để hiển thị tổng kết và màn hình xem lại sau khi hoàn thành lượt.

Khi đóng ứng dụng, dữ liệu lượt hiện tại có thể mất. Các bản ghi QuestionProgress đã được lưu trước đó vẫn phải tồn tại.

### 7.1. Mô hình phiên ôn tập trong bộ nhớ

```csharp
sealed class StudySession
{
    public required int SubjectId { get; init; }
    public required SessionMode Mode { get; init; }      // Random | ReviewPriority
    public required IReadOnlyList<SessionItem> Items { get; init; }
    public int CurrentIndex { get; set; }
}

sealed class SessionItem
{
    public required int QuestionId { get; init; }
    public required string Content { get; init; }
    public string? Explanation { get; init; }
    public required IReadOnlyList<SessionOption> Options { get; init; } // đã trộn thứ tự
    public int? SelectedOptionId { get; set; }
    public bool? IsCorrect { get; set; }                 // null = chưa chốt
}

sealed class SessionOption
{
    public required int AnswerOptionId { get; init; }
    public required string Content { get; init; }
    public required bool IsCorrect { get; init; }
}
```

- `Options` đã trộn ngẫu nhiên; `SessionOption.IsCorrect` là nguồn duy nhất để chấm điểm — không so sánh theo chỉ số hiển thị.
- `CurrentIndex` chỉ tiến, không lùi. Phiên kết thúc khi `Items.All(i => i.IsCorrect is not null)`.
- Không lưu `StudySession` xuống database.

### 7.2. Lưu câu hỏi và lựa chọn (một transaction)

```text
begin transaction
if creating:
    insert Question -> @questionId
else:
    update Question (Content, Explanation, UpdatedAt)
    @questionId = existing id

-- 4 lựa chọn được upsert theo (QuestionId, DisplayOrder)
for label in A..D:
    upsert AnswerOption (QuestionId, DisplayOrder, Content, IsCorrect)

-- nếu lựa chọn đúng bị đổi so với trước khi sửa
if correctOptionChanged:
    delete from QuestionProgress where QuestionId = @questionId

commit
```

- Kiểm tra "đủ 4 lựa chọn, đúng một đáp án đúng" trước khi mở transaction.
- Xóa câu hỏi chỉ cần một câu lệnh; `AnswerOption` và `QuestionProgress` xóa theo cascade.
- Xóa môn học chỉ cần một câu lệnh; cascade xuống `Question` → `AnswerOption`/`QuestionProgress`.

---

## 8. Import CSV/Excel

### 8.1. Mapping

| File column | Database field |
|---|---|
| `Question` | `Question.Content` |
| `OptionA` | `AnswerOption.Content` |
| `OptionB` | `AnswerOption.Content` |
| `OptionC` | `AnswerOption.Content` |
| `OptionD` | `AnswerOption.Content` |
| `CorrectAnswer` | `AnswerOption.IsCorrect` |
| `Explanation` | `Question.Explanation` |

`SubjectId` được lấy từ môn học đích do người dùng chọn trong giao diện import, không bắt buộc lặp lại trong từng dòng file.

### 8.2. Validation

- Kiểm tra các cột bắt buộc theo tên, không phân biệt hoa thường, có trim.
- Kiểm tra nội dung câu hỏi và cả 4 lựa chọn không rỗng.
- Kiểm tra `CorrectAnswer` chỉ nhận đúng một ký tự A, B, C hoặc D.
- Kiểm tra file có ít nhất một dòng dữ liệu và không vượt quá 10.000 dòng.
- Chính sách **all-or-nothing**: nếu có bất kỳ dòng lỗi nào, không dòng nào được ghi.
- Ghi dữ liệu theo một transaction duy nhất sau khi toàn bộ dữ liệu đã hợp lệ; lỗi giữa chừng thì rollback toàn bộ.
- Mỗi câu import được tạo kèm 4 `AnswerOption` với `DisplayOrder` 1–4 và một `IsCorrect = 1`.

#### 8.2.1. Thứ tự xử lý khi import

```text
1. Đọc header, chuẩn hóa tên cột.
2. Kiểm tra đủ cột bắt buộc — thiếu thì dừng ngay, không đọc dữ liệu.
3. Duyệt từng dòng dữ liệu (bỏ qua dòng trống), validate, gom danh sách lỗi kèm số dòng thực tế.
4. Nếu danh sách lỗi khác rỗng: hiển thị các lỗi, không ghi gì, kết thúc.
5. Nếu hợp lệ toàn bộ: mở transaction, insert Question + 4 AnswerOption cho mỗi dòng, commit.
6. Lỗi khi commit: rollback, báo lỗi cho người dùng.
```

---

## 9. Index, constraint và schema tham khảo

- Index `Question.SubjectId` để truy vấn câu hỏi theo môn.
- Index `AnswerOption.QuestionId` để lấy lựa chọn của câu.
- Unique index `AnswerOption(QuestionId, DisplayOrder)`.
- Index `QuestionProgress.Status` nếu cần lọc nhóm câu theo trạng thái.
- Foreign key phải được bật trong SQLite connection (`PRAGMA foreign_keys = ON;`) cho mỗi kết nối.
- Sử dụng transaction khi lưu câu hỏi cùng các lựa chọn.
- Sử dụng transaction khi import nhiều câu hỏi.

### 9.1. DDL tham khảo

```sql
PRAGMA foreign_keys = ON;
PRAGMA journal_mode = WAL;

CREATE TABLE Subject (
    SubjectId  INTEGER PRIMARY KEY AUTOINCREMENT,
    Name       TEXT    NOT NULL CHECK (length(trim(Name)) BETWEEN 1 AND 200),
    CreatedAt  TEXT    NOT NULL,
    UpdatedAt  TEXT    NOT NULL
);

CREATE UNIQUE INDEX UX_Subject_Name ON Subject (lower(trim(Name)));

CREATE TABLE Question (
    QuestionId  INTEGER PRIMARY KEY AUTOINCREMENT,
    SubjectId   INTEGER NOT NULL REFERENCES Subject (SubjectId) ON DELETE CASCADE,
    Content     TEXT    NOT NULL CHECK (length(trim(Content)) BETWEEN 1 AND 2000),
    Explanation TEXT    NULL CHECK (Explanation IS NULL OR length(Explanation) <= 5000),
    CreatedAt   TEXT    NOT NULL,
    UpdatedAt   TEXT    NOT NULL
);

CREATE INDEX IX_Question_SubjectId ON Question (SubjectId);

CREATE TABLE AnswerOption (
    AnswerOptionId INTEGER PRIMARY KEY AUTOINCREMENT,
    QuestionId     INTEGER NOT NULL REFERENCES Question (QuestionId) ON DELETE CASCADE,
    Content        TEXT    NOT NULL CHECK (length(trim(Content)) BETWEEN 1 AND 1000),
    IsCorrect      INTEGER NOT NULL CHECK (IsCorrect IN (0, 1)),
    DisplayOrder   INTEGER NOT NULL CHECK (DisplayOrder IN (1, 2, 3, 4))
);

CREATE UNIQUE INDEX UX_AnswerOption_Question_Order ON AnswerOption (QuestionId, DisplayOrder);

CREATE TABLE QuestionProgress (
    QuestionId     INTEGER PRIMARY KEY REFERENCES Question (QuestionId) ON DELETE CASCADE,
    Status         TEXT    NOT NULL CHECK (Status IN ('Correct', 'Incorrect')),
    LastAnsweredAt TEXT    NOT NULL
);

CREATE INDEX IX_QuestionProgress_Status ON QuestionProgress (Status);
```

Ghi chú:

- Ràng buộc "mỗi câu đúng 4 lựa chọn và đúng một `IsCorrect = 1`" không thể biểu diễn trực tiếp bằng CHECK đơn bảng. Kiểm tra trong application logic khi lưu, bên trong cùng transaction.
- Xóa `Question` cascade xuống `AnswerOption` và `QuestionProgress`; xóa `Subject` cascade xuống `Question`.

---

## 10. Những gì cố ý chưa lưu

Phiên bản đầu không có các bảng:

- `StudySession`
- `StudySessionQuestion`
- `AnswerHistory`
- `User`
- `UserAccount`

Lý do: yêu cầu hiện tại không cần khôi phục session, xem lịch sử các lượt học cũ hoặc quản lý nhiều người dùng. Chỉ lưu trạng thái gần nhất của từng câu hỏi.

## 11. Migration

- Dùng `PRAGMA user_version` để đánh dấu phiên bản schema. Phiên bản đầu: `user_version = 1`.
- Mỗi lần khởi động, nếu `user_version` thấp hơn phiên bản hiện tại thì chạy migration tương ứng trong một transaction.
- Không dùng thư viện migration bên ngoài; mỗi bước là một script SQL chạy tuần tự.
