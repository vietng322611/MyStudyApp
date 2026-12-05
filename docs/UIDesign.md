# UI Design Specification
## Offline Study App — Anki-inspired Utilitarian Minimalism

- **Phiên bản:** 1.0
- **Loại tài liệu:** UI specification (design tokens + screen specs + component specs)
- **Nền tảng:** Desktop Windows, Avalonia UI 11 (XAML + MVVM)
- **Ngôn ngữ giao diện:** Tiếng Anh
- **Ngôn ngữ tài liệu:** Tiếng Việt
- **Tham chiếu:** `docs/SRS.md`, `docs/UseCases.md`, `docs/DataDesign.md`, `.temp/UI-Design-Direction.md`
- **Phương pháp:** `design-taste-frontend` (anti-default, design read, dials, pre-flight) + `minimalist-ui` (warm monochrome, biên 1px, typographic contrast, không gradient/đổ bóng nặng)

---

## 0. Design Read

> **Reading this as:** một công cụ ôn tập desktop cá nhân cho một người dùng tự học, với ngôn ngữ thị giác *utilitarian minimalism* học từ Anki, nghiêng về warm-monochrome + một accent duy nhất + phản hồi đúng/sai dạng pastel, không dashboard, không illustration, không animation trình diễn.

Ba dial (đã suy ra từ brief, dùng làm biến toàn cục cho tài liệu này):

| Dial | Giá trị | Lý do |
|---|---:|---|
| `DESIGN_VARIANCE` | **3** | App công cụ, bố cục phải ổn định giữa các câu hỏi. Không bất đối xứng trang trí. |
| `MOTION_INTENSITY` | **2** | Chỉ motion báo hiệu trạng thái. Không scroll-reveal, không parallax, không marquee. |
| `VISUAL_DENSITY` | **6** | Bảng danh sách cần quét nhanh; màn hình Study thì thoáng (density cục bộ = 3). |

### 0.1. Điểm xung đột giữa hai skill và cách chốt

| Xung đột | Quyết định |
|---|---|
| `minimalist-ui` khuyến nghị serif cho heading; `design-taste-frontend` cấm serif mặc định | **Không dùng serif.** Đây là app công cụ, không phải editorial. Phân cấp bằng size/weight/tracking trên **một** family sans duy nhất. |
| `minimalist-ui` cho phép pill cho tag; `design-taste-frontend` cấm pill cho container lớn | Pill **chỉ** dùng cho status badge và count chip cao ≤ 22px. Button, input, card không pill. |
| `minimalist-ui` gợi ý `Inter` bị cấm; `design-taste-frontend` cấm `Inter` mặc định | Dùng **Inter** có lý do rõ: đây là UI công cụ trung tính, cần phủ dấu tiếng Việt đầy đủ và bundle offline. Ghi rõ override này, không dùng thêm family thứ hai cho heading. |
| Ẩn dụ Anki (deck/list) vs. yêu cầu SRS (bảng thống kê môn) | Dùng **table-first** như màn Decks/Browse của Anki, không dùng card grid. |

---

## 1. Nguyên tắc thị giác (bắt buộc)

1. **Nội dung là giao diện.** Không hero, không banner, không illustration. Vùng đọc là trung tâm.
2. **Cấu trúc bằng đường kẻ, không bằng bóng.** Mọi phân tách dùng `1px` border hoặc nền surface khác canvas. Không `shadow-md/lg`.
3. **Một accent duy nhất** cho toàn app: ink blue. Xanh/đỏ pastel chỉ dành cho ngữ nghĩa Correct/Incorrect.
4. **Bất biến bố cục giữa các câu hỏi.** Question block, option list, action bar luôn cùng vị trí và cùng kích thước — người dùng không phải "tìm lại" nút.
5. **Không dùng màu làm tín hiệu duy nhất.** Correct/Incorrect luôn kèm icon + nhãn chữ.
6. **Không có gì chuyển động khi người dùng đang đọc.** Motion chỉ xuất hiện khi trạng thái đổi.
7. **Tiếng Việt phải hiển thị đúng.** Font phải có đủ dấu; không dùng font thiếu glyph.
8. **Không thêm chức năng ngoài SRS** để "làm đẹp" giao diện: không auth, không chart, không streak, không avatar, không sidebar nhiều cấp.

---

## 2. Design Tokens

Tất cả token đặt trong `src/MyStudyApp/Styles/Tokens.axaml` dưới dạng `SolidColorBrush`, `x:Double`, `FontFamily`.

### 2.1. Color — Warm Monochrome

| Token | Hex | Dùng cho |
|---|---|---|
| `Canvas` | `#F7F6F3` | Nền cửa sổ, vùng ngoài panel |
| `Surface` | `#FFFFFF` | Panel, table, dialog, vùng đọc câu hỏi |
| `SurfaceMuted` | `#FBFAF8` | Header table, zebra row, track của progress |
| `SurfaceSunken` | `#F2F0EC` | Option row mặc định, ô input disabled |
| `BorderSubtle` | `#E7E5E1` | Đường kẻ 1px mặc định (thay cho shadow) |
| `BorderStrong` | `#D5D2CB` | Viền input focus chưa active, separator mạnh |
| `TextPrimary` | `#1C1B19` | Tiêu đề, nội dung câu hỏi, số liệu chính |
| `TextSecondary` | `#6B6863` | Nhãn, metadata, helper text |
| `TextTertiary` | `#9A968F` | Placeholder, disabled text, số thứ tự |
| `Accent` | `#1F6C9F` | Hành động chính, focus ring, link, progress fill |
| `AccentHover` | `#19587F` | Hover của primary button |
| `AccentSurface` | `#E1F3FE` | Nền option đang chọn, chip accent |
| `CorrectSurface` | `#EDF3EC` | Nền option đúng sau khi chốt |
| `CorrectBorder` | `#7FA37F` | Viền option đúng |
| `CorrectText` | `#346538` | Nhãn "Correct", icon check |
| `IncorrectSurface` | `#FDEBEC` | Nền option sai / option người dùng chọn sai |
| `IncorrectBorder` | `#C98A8A` | Viền option sai |
| `IncorrectText` | `#9F2F2D` | Nhãn "Incorrect", icon x |
| `WarningSurface` | `#FBF3DB` | Cảnh báo import, thông báo không chặn |
| `WarningText` | `#956400` | Chữ cảnh báo |
| `Overlay` | `#1C1B1980` | Scrim sau modal (80% alpha) |

Quy tắc:
- Không dùng `#000000` tuyệt đối cho chữ.
- Không gradient ở bất kỳ đâu, kể cả subtle.
- Không dùng Accent cho nền diện rộng > 15% màn hình; Accent chỉ cho control và focus.
- Không đổi accent giữa các màn hình (color consistency lock).

### 2.2. Typography

| Token | Giá trị |
|---|---|
| `FontUi` | `avares://MyStudyApp/Assets/Fonts#Inter` (fallback `Segoe UI Variable Text, Segoe UI`) |
| `FontMono` | `avares://MyStudyApp/Assets/Fonts#JetBrainsMono` (fallback `Consolas`) |
| `Text.Display` | 28 / 34, weight 600, tracking `-0.02em` |
| `Text.Title` | 20 / 28, weight 600, tracking `-0.01em` |
| `Text.Section` | 15 / 22, weight 600, tracking `0` |
| `Text.Body` | 14 / 22, weight 400 |
| `Text.BodyStrong` | 14 / 22, weight 600 |
| `Text.Question` | 19 / 30, weight 500, tracking `-0.005em` |
| `Text.Option` | 15 / 24, weight 400 |
| `Text.Small` | 13 / 20, weight 400 |
| `Text.Meta` | 12 / 18, weight 500, tracking `0.04em`, UPPERCASE — chỉ dùng cho table header |
| `Text.Caption` | 12 / 18, weight 400, màu `TextTertiary` |
| `Text.Number` | Mono 14 / 20, `tabular-nums` cho mọi cột số |

Quy tắc:
- Không quá 5 bậc chữ trên một màn hình.
- Không italic cho nội dung câu hỏi, trừ khi người dùng tự nhập.
- Không dùng `Text.Meta` (uppercase) cho nhãn thường — chỉ cho header bảng và bộ lọc segmented. Tránh "eyebrow trên mọi section".
- Nội dung câu hỏi dài: không truncate, cho wrap; max chiều rộng vùng đọc 720px.

### 2.3. Spacing (grid 4)

| Token | px |
|---|---:|
| `Space.1` | 4 |
| `Space.2` | 8 |
| `Space.3` | 12 |
| `Space.4` | 16 |
| `Space.5` | 24 |
| `Space.6` | 32 |
| `Space.7` | 48 |

Khoảng cách mặc định: padding trong panel `Space.5`; khoảng giữa các option `Space.2`; giữa câu hỏi và danh sách option `Space.5`; giữa section `Space.6`.

### 2.4. Radius (shape consistency lock)

| Thành phần | Radius |
|---|---:|
| Input, button, checkbox, segmented control | 6 |
| Panel, table container, dialog, option row | 10 |
| Status badge, count chip (cao ≤ 22) | 999 (pill) |
| Progress bar | 2 |

Không có radius 0 (quá brutalist) và không dùng pill cho button/card.

### 2.5. Elevation

| Token | Giá trị |
|---|---|
| `Elevation.None` | Không có (mặc định cho mọi thứ) |
| `Elevation.Popover` | `0 8px 24px rgba(28,27,25,0.06)` + `1px BorderSubtle` — chỉ dùng cho dialog/menu/dropdown |

Không dùng shadow cho card, row, hay panel nội dung. Card "nổi" bằng `1px border` và nền `Surface` trên `Canvas`.

### 2.6. Layout

| Token | Giá trị |
|---|---:|
| `Window.Min` | 900 × 600 |
| `Window.Default` | 1180 × 760 |
| `Content.MaxWidth` | 1040 |
| `Study.ColumnWidth` | 720 |
| `Review.ListWidth` | 280 (min 240, max 340) |
| `TopBar.Height` | 48 |
| `ActionBar.Height` | 64 |
| `Table.RowHeight` | 40 (compact), 56 (two-line question row) |

Resize: content dùng `max 1040px` + căn giữa; ở cửa sổ hẹp, panel co về full width với padding `Space.5`. Không cần layout mobile.

---

## 3. App Shell

Một cửa sổ duy nhất, không sidebar nhiều cấp. Điều hướng là **top bar + một vùng nội dung**.

```text
┌───────────────────────────────────────────────────────────────────────┐
│  MyStudy            Subjects   Questions   Import          ⚙  ← 48px  │
├───────────────────────────────────────────────────────────────────────┤
│                                                                       │
│   ┌─────────────────────────────────────────────────────────────┐     │
│   │  Content (max 1040, căn giữa, padding 24)                   │     │
│   └─────────────────────────────────────────────────────────────┘     │
│                                                                       │
└───────────────────────────────────────────────────────────────────────┘
```

Chi tiết top bar:
- Trái: wordmark chữ `MyStudy` (`Text.Section`, `TextPrimary`), không logo icon.
- Giữa-trái: 3 tab điều hướng dạng text `Subjects` / `Questions` / `Import`. Tab active: `TextPrimary` + gạch chân 2px `Accent` bám đáy top bar. Tab inactive: `TextSecondary`, hover → `TextPrimary`.
- Phải: icon Settings dạng ghost button 32×32.
- `Questions` và `Import` khi chưa chọn môn: vẫn bấm được, hiển thị trạng thái cần chọn môn (xem 4.2).
- Không có breadcrumb nhiều dòng. Ngữ cảnh môn hiển thị dạng dòng phụ dưới tiêu đề trang: `Biology · 128 questions`.
- Khi đang trong Study: top bar **thu gọn** — chỉ còn nút `Quit session` (secondary, trái) và `Câu x / Tổng` (giữa, mono). Ẩn 3 tab để không khuyến khích rời phiên giữa chừng.
  `Quit session` dùng **secondary** chứ không dùng ghost: ghost không có viền nên trông như chữ thường, người dùng không nhận ra đó là nút.

---

## 4. Screen Specifications

### 4.1. Subjects (Home)

Màn mặc định sau khi mở app.

```text
Subjects                                                    [ New subject ]
Biology · 128 questions

┌────────────────────────────────────────────────────────────────────────────┐
│ SUBJECT                          CORRECT   INCORRECT   TOTAL            ▸  │
├────────────────────────────────────────────────────────────────────────────┤
│ Biology                              82          19      128          Study│
│ World History                         6           3       40            ... │
│ Japanese N3                           0           0        0      No questions│
├────────────────────────────────────────────────────────────────────────────┤
```

- Container: `Surface`, border 1px, radius 10. Header row: `SurfaceMuted`, `Text.Meta`, chiều cao 36.
- Cột: Subject flex; Correct / Incorrect / Total cố định 96px, căn phải, `Text.Number`.
- Row height 56. Hover row: nền `SurfaceMuted`. Row focus (keyboard): viền trong 1px `Accent`.
- Hành động: `Study` là **primary text button** ở cuối row (hiện khi hover hoặc khi row được focus); double-click row cũng mở Study setup. Row menu `...` (ghost) chứa `Rename`, `Delete`.
- Môn chưa có câu hỏi: cột số về 0, action thay bằng text `No questions` (`TextTertiary`) + link `Add questions` → mở Questions của môn đó.
- Counter phụ (không phải bảng): dòng `Biological · 128 questions` dưới tiêu đề trang, `TextSmall` `TextSecondary`.
- Không có stat card, không có "streak", không có chart.
- Footer của trang: `Total: 168 questions across 3 subjects` (`TextSmall`, `TextTertiary`) — một dòng, không phải widget.

**Empty state (chưa có môn):**

```text
                No subjects yet
        Create a subject to start building
              your question bank.
              [ New subject ]
```
Căn giữa trong vùng content, max-width 360, không illustration. `Text.Title` + `Text.Body` `TextSecondary` + một primary button.

**States:** loading = 6 skeleton row (chiều cao 56, nền `SurfaceMuted`, radius 6, shimmer tắt — chỉ opacity 60%); error = inline khối `WarningSurface` phía trên bảng kèm `Retry`.

---

### 4.2. Questions (Browse)

Anki Browse-inspired: bảng + tìm kiếm + panel sửa.

```text
Questions
Biology · 128 questions                              [ Import ]  [ + New question ]

Search [_______________________________] ⨯

┌─────────────────────────────────────────────────────────────────────┐
│ Question                                            Status          │
├─────────────────────────────────────────────────────────────────────┤
│ What is the powerhouse of the cell?                 ● Correct       │
│ Which organ produces insulin?                       ○ Unanswered    │
│ What does DNA stand for?                            ✕ Incorrect     │
└─────────────────────────────────────────────────────────────────────┘
```

Quyết định layout:
- Một vùng duy nhất, **không** split pane ở màn danh sách. Sửa câu hỏi mở ở **screen riêng** (xem 4.3) để tránh panel hẹp làm hỏng form 4 lựa chọn.
- Search box đặt ngay dưới tiêu đề, full width tối đa 360, có icon kính lúp 16 và nút clear. Lọc ở service (≤ 300 ms), không lọc trong UI.
- Danh sách: row 2 dòng.
  - Dòng 1: nội dung câu hỏi, 1 dòng, ellipsis khi quá dài (`Text.Body`, `TextPrimary`).
  - Dòng 2: `A · B · C · D` rút gọn đáp án đúng — dạng `Correct: B` + tối đa 60 ký tự của lựa chọn đó (`Text.Small`, `TextSecondary`). Không hiển thị 4 lựa chọn đầy đủ.
- Cột phải mỗi row: study status dot + label (`Correct` / `Incorrect` / `Unanswered`) — chỉ hiển thị khi cần quản lý; dùng badge pastel cao 20.
- Hover row: hiện 2 ghost icon button `Edit` (bút) và `Delete` (thùng rác), kích thước 28.
- Chọn row: nền `AccentSurface` với viền trái 2px `Accent`. Multi-select checkbox chỉ bật khi thực sự cần thao tác hàng loạt — phiên bản này **không** có bulk action, nên ẩn checkbox mặc định, chỉ giữ nếu dùng để chọn nhanh. → **Bỏ checkbox** trong v1.
- Empty (chưa có câu hỏi): `No questions in Biology` + `Create the first question` + `Import from file`.
- Empty (search không khớp): `No questions match "insulin"` + `Clear search`. Không hiện nút tạo câu.
- Empty (chưa chọn môn): chọn môn bằng một dropdown/select inline ở đầu trang, hoặc quay lại Subjects. **Không** hiển thị bảng rỗng vô nghĩa.

**Subject switcher:** select 160–220px ở dòng tiêu đề, hiển thị `Biology ▾`. Giữ đúng một cơ chế chuyển môn trong toàn app.

---

### 4.3. Question Editor (Create / Edit)

Màn riêng, full content width tối đa 840.

```text
← Questions / Biology

New question                                  Cancel   [ Save question ]

Question
┌──────────────────────────────────────────────────────────────────────┐
│ Which organ produces insulin?                                        │
└──────────────────────────────────────────────────────────────────────┘
0 / 2000

Options                                        Correct answer
┌────┬──────────────────────────────────┬───────────────────────────────┐
│ A  │ Pancreas                         │ ( ) A  ( ) B  ( ) C  ( ) D    │
├────┼──────────────────────────────────┼───────────────────────────────┤
│ B  │ Liver                            │                               │
├────┼──────────────────────────────────┼───────────────────────────────┤
│ C  │ Kidney                           │                               │
├────┼──────────────────────────────────┼───────────────────────────────┤
│ D  │ Spleen                           │                               │
└────┴──────────────────────────────────┴───────────────────────────────┘

Explanation
┌──────────────────────────────────────────────────────────────────────┐
│ Beta cells in the islets of Langerhans secrete insulin.              │
└──────────────────────────────────────────────────────────────────────┘
0 / 5000
```

Chi tiết:
- Option row: label A–D cố định trong cột 36px, `FontMono`, `TextTertiary`. Input chiếm phần còn lại.
- Chọn đáp án đúng: **radio** ở cột phải, mỗi radio có label A–D. Radio đang chọn: `Accent`. Không tô nền xanh lá cho option "đúng" trong chế độ biên tập — tránh nhầm với trạng thái Correct của tiến trình (theo yêu cầu 5.2 của brief).
- Khi radio được chọn, viền trái option row đổi sang 2px `Accent` + nền `AccentSurface` 40% — một tín hiệu duy nhất, không dùng badge "Correct".
- Explanation: multiline, tối thiểu 3 dòng, auto-grow tới 10 dòng rồi scroll.
- Counter ký tự: `Text.Caption`, chuyển `IncorrectText` khi vượt giới hạn.
- Hành động: `Cancel` (secondary) và `Save question` (primary). Sticky action row dưới cùng khi content dài.
- Validate: lỗi hiển thị **dưới field** (`Text.Small`, `IncorrectText`), đồng thời field có viền `IncorrectBorder`. Không dùng dialog cho lỗi validate. Không dùng toast cho lỗi field.
- Nếu sửa mà đổi đáp án đúng: hiển thị inline note dưới radio — `Changing the correct answer resets this question's progress.` (`WarningText`, icon info).
- Header editor là breadcrumb một dòng, không phải top bar riêng.

---

### 4.4. Import

Một màn, ba bước dọc theo cùng một cột 840px. Không wizard nhiều trang.

```text
Import questions

1  File
┌──────────────────────────────────────────────────────────────────────┐
│ [ Choose file ]   questions-biology.csv · CSV · 214 rows             │
└──────────────────────────────────────────────────────────────────────┘

2  Destination
Subject  [ Biology ▾ ]        or  [ + New subject ]

3  Review
┌──────────────────────────────────────────────────────────────────────┐
│ ROWS 214      VALID 211      ERRORS 3                                │
├──────────────────────────────────────────────────────────────────────┤
│ Row 18    OptionC is empty                                           │
│ Row 92    CorrectAnswer must be A, B, C or D — found "E"             │
│ Row 140   Question exceeds 2000 characters                           │
└──────────────────────────────────────────────────────────────────────┘

Preview (first 5 valid rows)                              [ View all ]
┌────┬────────────────────────────┬────┬────┬────┬────┬──────────────┐
│ #  │ Question                   │ A  │ B  │ C  │ D  │ Correct      │
├────┼────────────────────────────┼────┼────┼────┼────┼──────────────┤
│ 2  │ Which organ produces...    │ Pa…│ Li…│ Ki…│ Sp…│ A            │
└────┴────────────────────────────┴────┴────┴────┴────┴──────────────┘

[ Download template ]                                Cancel  [ Import ]
```

- Bước đánh số bằng chữ số trong ô vuông 24×24, border 1px, radius 6 (không dùng icon tròn nhiều màu).
- File chip: `SurfaceMuted`, border 1px, mono cho tên file.
- Bảng đếm: 3 số lớn (`Text.Title`, mono) + nhãn nhỏ uppercase. Khi có lỗi, số ERRORS đổi sang `IncorrectText`; khi 0 lỗi, `CorrectText`.
- Danh sách lỗi: `ErrorRow` — số dòng mono 56px + mô tả. Số dòng dùng `FontMono` và `IncorrectText`; row không có nền đỏ, chỉ có separator 1px. Khi > 8 lỗi: vùng scroll cao tối đa 240px + dòng `+ 42 more errors` và nút `Copy all errors`.
- Preview: `DataGrid` read-only, mono cho cột #, ellipsis cho ô, cột Correct căn giữa.
- Nút `Import`: disabled khi lỗi > 0 (opacity 40%, không đổi nền thành xám lạnh). Kèm helper text phía dưới: `Fix all errors before importing. Nothing is saved while errors remain.`
- Không có nền vàng cho toàn bộ khối review; chỉ có đường kẻ. Tránh "warning banner" lớn.

**States:** chưa chọn file (chỉ bước 1, các bước sau mờ 40% và không tương tác); file sai định dạng → inline error ở bước 1 kèm tên file; đang parse → skeleton cho bảng đếm + preview; import thành công → thay khối review bằng kết quả `214 questions imported into Biology.` + `View questions` + `Import another file`.

---

### 4.5. Study Setup (dialog)

```text
┌──────────────────────────────────────────────┐
│ Study Biology                            ✕   │
├──────────────────────────────────────────────┤
│ Questions in this session                    │
│ [ 30 ]   of 128 available                    │
│                                              │
│ Question order                               │
│ (•) Random          ( ) Review priority      │
│                                              │
│ Review priority picks unanswered and          │
│ incorrect questions first, then fills with    │
│ correct ones.                                │
├──────────────────────────────────────────────┤
│                        Cancel   [ Start ]    │
└──────────────────────────────────────────────┘
```

- Dialog rộng 420, padding `Space.5`, nền `Surface`, radius 10, scrim `Overlay`, elevation `Popover` (ngoại lệ duy nhất được dùng shadow).
- Numeric input 96px, có stepper ± (32×32, ghost, border trái/phải). Mặc định `30`, giới hạn 1–1000.
- Helper dưới input đổi động: `30 of 128 available` hoặc khi thiếu câu: `Only 12 questions available. This session will use all 12.`
- Radio group dạng 2 hàng dọc, mỗi hàng là một row 44px có border 1px; chọn thì border `Accent` + nền `AccentSurface`. Diễn giải chỉ hiển thị cho lựa chọn đang chọn (tránh 2 khối text cạnh nhau).
- `Start` disabled khi môn không có câu hợp lệ; kèm helper `This subject has no questions yet. Add questions to start studying.`
- `Enter` = Start, `Esc` = Cancel.

---

### 4.6. Study — Question Screen (màn quan trọng nhất)

```text
┌───────────────────────────────────────────────────────────────────────┐
│ Quit session              12 / 30                                     │
│ ──────────────────────────────────────────────░░░░░░░░░░░░░░░░░░░░░░  │
├───────────────────────────────────────────────────────────────────────┤
│                                                                       │
│                    Which organ produces insulin?                      │
│                                                                       │
│  ┌─────────────────────────────────────────────────────────────────┐  │
│  │ 1   Pancreas                                                    │  │
│  └─────────────────────────────────────────────────────────────────┘  │
│  ┌─────────────────────────────────────────────────────────────────┐  │
│  │ 2   Liver                                                       │  │
│  └─────────────────────────────────────────────────────────────────┘  │
│  ┌─────────────────────────────────────────────────────────────────┐  │
│  │ 3   Kidney                                                      │  │
│  └─────────────────────────────────────────────────────────────────┘  │
│  ┌─────────────────────────────────────────────────────────────────┐  │
│  │ 4   Spleen                                                      │  │
│  └─────────────────────────────────────────────────────────────────┘  │
│                                                                       │
├───────────────────────────────────────────────────────────────────────┤
│                                                     [ Check answer ]  │
└───────────────────────────────────────────────────────────────────────┘
```

Bố cục:
- Cột nội dung 720px căn giữa theo chiều ngang; question block bắt đầu cách top bar `Space.6`, không dùng vertical centering (tránh nhảy khi câu ngắn/dài).
- Progress: text `12 / 30` mono `TextSmall` `TextSecondary` + thanh 2px full width dưới top bar. Track `SurfaceMuted`, fill `Accent`. **Không** hiển thị phần trăm lớn, không đếm ngược, không "time left".
- Question: `Text.Question`, max 720px, không truncate. Nếu > 6 dòng: vùng question có max-height 40vh và scroll — action bar vẫn luôn hiển thị.
- Option row: cao tối thiểu 56, padding `Space.4`, border 1px `BorderSubtle`, radius 10, nền `SurfaceSunken`. Trái: số `1–4` trong ô 24×24, mono, `TextTertiary` — số này là **phím tắt**, khớp 1–4.
- Hover option: nền `Surface`, border `BorderStrong`.
- Selected (chưa chốt): nền `AccentSurface`, border `Accent`, số đổi sang `Accent`. Chưa có dấu đúng/sai.
- Action bar: cao 64, nền `Surface`, border-top 1px, nút `Check answer` primary căn phải. Disabled khi chưa chọn option, kèm helper bên trái `Select an option` (`TextTertiary`) — không dùng tooltip thay cho helper.

**Sau khi chốt (submitted):**

```text
│ ──────────────────────────────────────────────░░░░░░░░░░░░░░░░░░░░░░  │
│  ✓  Correct                                                           │
│                    Which organ produces insulin?                      │
│  ┌─────────────────────────────────────────────────────────────────┐  │
│  │ 1 ✓ Pancreas                          Correct answer            │  │  ← CorrectSurface / CorrectBorder
│  └─────────────────────────────────────────────────────────────────┘  │
│  ┌─────────────────────────────────────────────────────────────────┐  │
│  │ 2   Liver                                                       │  │  ← disabled, opacity 60%
│  └─────────────────────────────────────────────────────────────────┘  │
│  ...                                                                  │
│  ┌─────────────────────────────────────────────────────────────────┐  │
│  │ Explanation                                                     │  │  ← Surface + border-top
│  │ Beta cells in the islets of Langerhans secrete insulin.         │  │
│  └─────────────────────────────────────────────────────────────────┘  │
├───────────────────────────────────────────────────────────────────────┤
│                                        [ Next ]  or Enter             │
└───────────────────────────────────────────────────────────────────────┘
```

Quy tắc phản hồi:
- Banner kết quả đặt **phía trên** câu hỏi, cao 40, gồm icon 16 + nhãn `Correct` / `Incorrect` (`Text.BodyStrong`). Không dùng khối lớn, không confetti.
- Đáp án đúng luôn được đánh dấu `✓` + nhãn `Correct answer` ở cột phải (cả khi người dùng trả lời đúng và sai).
- Nếu người dùng chọn sai: option đã chọn nhận `IncorrectSurface`/`IncorrectBorder` + icon `✕` + nhãn `Your answer`. Hai nhãn cùng tồn tại trên hai row khác nhau — không bao giờ gộp.
- Sau khi chốt: tất cả option chuyển `IsHitTestVisible=false`, cursor mặc định. Không có hiệu ứng "shake".
- Explanation: panel riêng dưới danh sách option, `Surface`, border 1px, radius 10, padding `Space.5`, tiêu đề nhỏ `Explanation` (`Text.Section`), nội dung `Text.Body` max-width 68ch. Nếu không có giải thích: ẩn toàn bộ panel (không hiện "No explanation").
- Action bar: `Check answer` → `Next` (primary). Bên phải có kbd hint `Enter` (xem 6.3). Với câu cuối, label là `See summary`.
- Ghi DB lỗi: banner đỏ inline phía trên action bar: `Could not save your progress. Try again.` + `Retry`. Option vẫn khoá, `Next` disabled.

**Keyboard:** `1`–`4` chọn option, `↑/↓` di chuyển selection, `Enter`/`Space` chốt, `Enter` tiếp = Next. Toàn bộ có focus ring rõ ràng (2px `Accent`, offset 2).

---

### 4.7. Summary

```text
Session complete

┌──────────────────────────────────────────────────────────────────────┐
│                                                                      │
│      66.7%                                                           │
│      correct in this session                                         │
│                                                                      │
│      20 correct      10 incorrect      30 total                      │
│                                                                      │
└──────────────────────────────────────────────────────────────────────┘

[ Review answers ]                              [ Back to subjects ]
```

- Card duy nhất trên màn, rộng 640, `Surface`, border 1px, radius 10, padding `Space.6`, căn giữa ngang.
- Số chính: `%` ở `Text.Display` mono (48px, weight 500). Nhãn dưới `Text.Body` `TextSecondary`.
- Ba số phụ: một hàng 3 cột chia bằng 1px border dọc (không dùng 3 card riêng). Giá trị mono `Text.Title`; Correct `CorrectText`, Incorrect `IncorrectText`, Total `TextPrimary`.
- Không biểu đồ, không vòng tròn phần trăm, không sao đánh giá.
- Ghi chú phân biệt phạm vi: dòng nhỏ dưới 3 số — `This session only. Subject totals are updated on the Subjects screen.` (`Text.Caption`).
- Hành động: `Review answers` primary, `Back to subjects` secondary. Thứ tự này cố định.
- Nếu 0 câu (không xảy ra theo luồng nhưng vẫn phòng): hiển thị `No questions answered.` và chỉ nút back.

---

### 4.8. Review Answers

```text
Summary / Review

[ All ] [ Incorrect only ] [ Correct only ]                 Back to summary

┌──────────────────────────┐  ┌───────────────────────────────────────────┐
│ 01  ✓ Which organ...     │  │  Question 02                              │
│ 02  ✕ What does DNA...   │  │  What does DNA stand for?                 │
│ 03  ✓ The powerhouse...  │  │                                           │
│ 04  ✕ Which of these...  │  │  ✕  Your answer     Deoxyribonucleic...   │
│ 05  ✓ ...                │  │  ✓  Correct answer  ...                   │
│                          │  │                                           │
│                          │  │  Explanation                              │
│                          │  │  ...                                      │
└──────────────────────────┘  └───────────────────────────────────────────┘
```

- Hai pane: list 280px cố định (border-right 1px), detail flex. Toàn bộ nằm trong container `Surface` radius 10.
- Mỗi row trong list cao 44: số thứ tự mono 2 chữ số (`TextTertiary`), icon trạng thái, nội dung 1 dòng ellipsis.
- Row đang xem: nền `AccentSurface`, viền trái 2px `Accent`.
- Filter: segmented control 3 mục, mỗi mục là text button, active dưới 2px `Accent`. Không dùng dropdown.
- Detail: question `Text.Question` (nhưng 17/26), rồi 4 option read-only với đánh dấu:
  - `✓ Correct answer` (CorrectSurface)
  - `✕ Your answer` (IncorrectSurface) — chỉ khi khác đáp án đúng
  - còn lại `SurfaceSunken`, opacity 80%
- Explanation panel như màn Study.
- Điều hướng: `↑/↓` đổi câu, `Esc`/`Back to summary` quay lại. Không thay đổi dữ liệu.
- Empty của filter: `No incorrect answers in this session.` — một dòng, không illustration.
- Lưu ý phân biệt: detail dùng nhãn `Your answer` / `Correct answer`, **không** dùng lại nhãn trạng thái tích luỹ (`Correct` / `Incorrect` của câu hỏi). Nếu cần hiển thị trạng thái hiện tại của câu, đặt ở footer detail: `Current status: Correct` (`Text.Caption`).

---

## 5. Component Specifications

### 5.1. Button

| Loại | Nền | Chữ | Border | Dùng cho |
|---|---|---|---|---|
| Primary | `Accent` | `#FFFFFF` | none | `Save question`, `Import`, `Start`, `Check answer`, `Next` |
| Secondary | `Surface` | `TextPrimary` | 1px `BorderStrong` | `Cancel`, `Back`, `Quit session`, `Review answers` (khi cần nhấn mạnh thứ hai) |
| Ghost | transparent | `TextSecondary` | none | icon button, hành động trong row. **Không dùng cho nút có nhãn chữ** — thiếu viền nên trông như text tĩnh. |
| Danger (outline) | transparent | `IncorrectText` | 1px `IncorrectBorder` | hành động phá huỷ: `Clear`, `Cancel` form, `Delete` |

Kích thước: height 36 (mặc định), 32 (compact trong row), 40 (primary ở action bar Study). Padding ngang 16 / 12 / 12. Radius 6. Không shadow.

States:
- hover: primary → `AccentHover`; secondary → nền `SurfaceMuted`; ghost → nền `SurfaceMuted`.
- active: `translateY(1px)` (dùng `RenderTransform`), không `scale` để tránh mờ chữ.
- focus: ring 2px `Accent`, offset 2, luôn hiển thị khi điều hướng bàn phím (`FocusAdorner`).
- disabled: opacity 40%, cursor arrow, không đổi màu chữ sang xám lạnh.

Label: tối đa 3 từ, không wrap. Không có hai nút cùng ý nghĩa trên một màn hình.

### 5.2. Option Row (Study / Review)

```
[ số ]  nội dung                                          [ nhãn trạng thái ]
```
- Height auto (min 56), padding 16, radius 10, border 1px.
- Số trong ô 24×24 `Surface` + border 1px `BorderSubtle`, mono 13.
- Nhãn trạng thái (`Correct answer` / `Your answer`) ở cột phải, `Text.Small` weight 600, màu tương ứng, kèm icon 14. Nhãn **không** nằm trong pill để tránh cảm giác badge marketing.

### 5.3. Table / Data Row

- Header sticky, nền `SurfaceMuted`, `Text.Meta`, height 36, border-bottom 1px.
- Row height 40 (list câu hỏi: 56). Separator: border-bottom 1px `BorderSubtle`. Không zebra cho bảng Subjects (chỉ hover), dùng zebra cho preview import để đọc cột.
- Cột số: `Text.Number`, căn phải, header căn phải.
- Không dùng border dọc giữa các cột (trừ Summary và Review split pane).

### 5.4. Input / Textarea

- Height 36 (textarea auto-grow), padding 8/12, radius 6, border 1px `BorderStrong`, nền `Surface`.
- Label **trên** input, `Text.Small` weight 500. Placeholder chỉ là gợi ý, không thay label.
- Focus: border `Accent` + ring 2px `AccentSurface` (offset 0).
- Error: border `IncorrectBorder` + text dưới field. Helper text luôn giữ chỗ (reserve 18px) để layout không nhảy.
- Không dùng floating label.

### 5.5. Status Badge / Count Chip

- Cao 20–22, padding 0/8, radius 999, `Text.Caption` weight 600.
- Correct: nền `CorrectSurface`, chữ `CorrectText`. Incorrect: `IncorrectSurface` / `IncorrectText`. Unanswered: `SurfaceSunken` / `TextSecondary`.
- Luôn có dot 6px phía trước label. Không dùng badge cho số liệu lớn (dùng mono number thay thế).

### 5.6. Segmented Control (filter)

- Container: border 1px, radius 6, nền `Surface`, height 32.
- Mỗi mục: padding 0/12, `Text.Small`. Active: nền `SurfaceMuted`, chữ `TextPrimary`, weight 600, gạch dưới 2px `Accent` (không đổi màu nền sang accent).
- Không dùng pill segmented.

### 5.7. Dialog

- Width 420 (setup) / 480 (confirm delete), radius 10, `Surface`, padding `Space.5`, elevation `Popover`.
- Tiêu đề `Text.Title` 18/26; nội dung `Text.Body`.
- Nút căn phải, secondary trước primary.
- Xác nhận xoá: tiêu đề `Delete "Biology"?`; body nêu rõ hậu quả `This deletes 128 questions and their progress. This cannot be undone.`; nút `Delete` dạng **Danger**, `Cancel` secondary. Không dùng "Are you sure?" chung chung.

### 5.8. Inline Message

| Loại | Nền | Border trái | Text |
|---|---|---|---|
| Info/Neutral | `SurfaceMuted` | none | `TextSecondary` |
| Warning | `WarningSurface` | 2px `WarningText` | `WarningText` |
| Error | `IncorrectSurface` | 2px `IncorrectText` | `IncorrectText` |
| Success | `CorrectSurface` | 2px `CorrectText` | `CorrectText` |

Radius 6, padding 12, icon 16 + text `Text.Small`. Không dùng cho lỗi field (dùng inline dưới field). Không dùng toast trừ khi thông báo không chặn và tự biến mất (import thành công).

### 5.9. kbd

`<kbd>` tương đương: `border 1px BorderSubtle`, `background SurfaceMuted`, `radius 4`, mono 11, padding 2/6. Chỉ dùng cho hint bàn phím ở action bar và màn Study.

---

## 6. Interaction, Motion, Keyboard

### 6.1. State matrix (bắt buộc cho mọi control)

| State | Biểu hiện |
|---|---|
| Default | nền + border theo spec |
| Hover | đổi nền 1 bậc (`Surface` ↔ `SurfaceMuted`), **không** đổi kích thước |
| Focus (keyboard) | ring 2px `Accent`, offset 2 — luôn hiện khi điều hướng bằng Tab |
| Selected | `AccentSurface` + border `Accent` |
| Disabled | opacity 40%, `IsHitTestVisible=false` |
| Submitted / Read-only | opacity 60% cho option không liên quan, không hover |
| Loading | skeleton khối cùng hình dạng, không spinner tròn |
| Error | border + text theo 5.4 |

### 6.2. Motion

- Thời lượng: 120–180 ms cho state, 200 ms cho dialog/pane.
- Easing: `cubic-bezier(0.16, 1, 0.3, 1)` (hoặc `QuadraticEaseOut` trong Avalonia).
- Chỉ animate `Opacity` và `RenderTransform`. Không animate layout property.
- Cho phép:
  - Fade 120ms khi đổi câu hỏi (giữa `Next`) — opacity 0→1, không slide.
  - Fade + scale 0.98→1 trong 160ms cho dialog.
  - Fade 120ms cho banner Correct/Incorrect.
- Cấm: confetti, shake, pulse vô hạn, typewriter, parallax, progress bar tự chạy, hover scale > 0.02, transition > 250ms.
- Tôn trọng "reduce motion" của Windows: tắt mọi transition, chỉ đổi trạng thái tức thời.

### 6.3. Keyboard map

| Ngữ cảnh | Phím | Hành động |
|---|---|---|
| Toàn app | `Ctrl+1/2/3` | Subjects / Questions / Import |
| Toàn app | `Ctrl+N` | New subject (Subjects) / New question (Questions) |
| Toàn app | `Ctrl+I` | Import |
| Study | `1..4` | Chọn option |
| Study | `↑` `↓` | Di chuyển selection |
| Study | `Enter` / `Space` | Check answer → Next |
| Study | `Esc` | Mở confirm `Quit session` (không thoát ngay) |
| Review | `↑` `↓` | Đổi câu |
| Review | `1..3` | All / Incorrect only / Correct only |
| Dialog | `Enter` / `Esc` | Primary / Cancel |
| Bảng | `↑` `↓` `Enter` | Di chuyển row / mở row |

Mọi phần tử tương tác phải tới được bằng `Tab` theo thứ tự thị giác (trên→dưới, trái→phải).

---

## 7. Accessibility

- Tương phản chữ: `TextPrimary` trên `Surface`/`Canvas` ≥ 12:1; `TextSecondary` ≥ 4.6:1; `TextTertiary` chỉ cho metadata không quan trọng, không cho nội dung cần đọc.
- Trạng thái Correct/Incorrect: **màu + icon + nhãn chữ**, đạt yêu cầu không phụ thuộc màu.
- Focus ring luôn hiển thị, không bị `IsTabStop` bỏ qua.
- Hit target tối thiểu 32×32 (icon button), 40 cho primary.
- DPI: dùng `Auto` scaling; kiểm tra ở 125% và 150%. Không dùng kích thước tuyệt đối cho chiều cao row nội dung.
- Không thông báo chỉ bằng màu hoặc chỉ bằng animation.
- Screen reader: set `AutomationProperties.Name` cho icon button; option row đọc `Option A, Pancreas, selected`; sau khi chốt đọc `Correct. Correct answer is A, Pancreas.`
- Không có âm thanh.

---

## 8. Content Rules (UI copy)

- Toàn bộ UI tiếng Anh, tập trung trong `Strings.resx`. Tài liệu này dùng nhãn tiếng Anh làm chuẩn.
- Câu ngắn, động từ chủ động, không jargon: `Save question`, `Check answer`, `Next`, `Review answers`.
- Không dùng: "Seamless", "Elevate", "Unleash", "Next-gen", "Oops!", "Something went wrong!" một mình.
- Lỗi nêu nguyên nhân cụ thể: `Option C is empty.` / `CorrectAnswer must be A, B, C or D — found "E".`
- Không dùng dấu chấm than, không emoji, không em-dash trang trí.
- Số liệu luôn có đơn vị ngữ cảnh: `30 questions`, `66.7%`, `12 / 30`.
- Empty state luôn nói **việc cần làm**, không chỉ nói trạng thái rỗng.

---

## 9. Avalonia Implementation Notes

### 9.1. Resource structure

```text
src/MyStudyApp/Styles/
  Tokens.axaml        # SolidColorBrush, x:Double spacing/radius, FontFamily
  Typography.axaml    # TextBlock styles: Display/Title/Section/Body/Question/Option/Small/Meta
  Controls.axaml      # Button (Primary/Secondary/Ghost/Danger), Input, Badge, Segmented, kbd, InlineMessage
  Screens.axaml       # style riêng cho Table row, OptionRow, ActionBar
App.axaml             # gộp 4 ResourceDictionary trên
```

Quy ước đặt key: `Brush.Canvas`, `Brush.Surface`, `Brush.Border.Subtle`, `Text.Body`, `Space.4`, `Radius.Control`, `Elevation.Popover`.

### 9.2. Control mapping

| UI | Control |
|---|---|
| Bảng Subjects / Questions | `ListBox` + `ItemTemplate` (không `DataGrid`, trừ preview import) — cần virtualization |
| Preview import | `DataGrid` read-only, `CanUserResizeColumns=true` |
| Option row | `RadioButton` restyled (`OptionRow` style) — dùng `RadioButton` để có group semantics và keyboard arrow miễn phí |
| Study progress | `ProgressBar` height 2, `Foreground = Accent`, `Background = SurfaceMuted` |
| Dialog | `Window` `ShowDialog` hoặc `ContentDialog`-style overlay; nền overlay dùng `Panel` + `Brush.Overlay` |
| Segmented filter | `ToggleButton` group hoặc `ListBox` horizontal với style riêng |
| kbd | `Border` + `TextBlock` (không có control sẵn) |
| Toast | `InfoBar` style tuỳ biến hoặc overlay `Border` góc dưới phải, auto-hide 3s |

### 9.3. Lưu ý kỹ thuật

- DPI: `Window` đặt `RenderOptions.BitmapInterpolationMode` mặc định; test ở 125%/150%.
- Font: đóng gói `Inter` + `JetBrainsMono` trong `Assets/Fonts` với `AvaloniaResource`; không tải font từ network.
- Tránh `BoxShadow` cho row/card. Chỉ dialog dùng `BoxShadow` (`0 8 24 0 #0F1C1B19`).
- `Transitions` chỉ khai báo cho `Opacity` và `RenderTransform` trên control cụ thể, không đặt global.
- Option row sau khi chốt: `IsHitTestVisible=false` + style `OptionRow.submitted`.
- Không set `Height` cố định cho vùng chứa câu hỏi; dùng `MaxHeight` + `ScrollViewer` để không phá layout khi câu dài.
- Danh sách 10.000 câu: bật virtualization (mặc định của `ListBox`), không bind `ItemsSource` bằng `ObservableCollection` thay đổi liên tục trong lúc scroll.

---

## 10. Pre-Flight Checklist (theo hai skill)

Trước khi chốt bất kỳ màn hình nào, kiểm tra:

**Anti-slop**
- [ ] Không có gradient, không glassmorphism, không mesh, không neon.
- [ ] Không có card-lồng-card; tối đa một lớp container.
- [ ] Không có 3 feature card đều nhau, không hero section, không "eyebrow" lặp trên mọi khối.
- [ ] Không có accent thứ hai ngoài ink blue + pastel ngữ nghĩa.
- [ ] Số liệu không giả vờ chính xác (không `92%` nếu không có dữ liệu thật).
- [ ] Không có hai CTA cùng ý nghĩa trên một màn.
- [ ] Không có emoji, không hand-rolled illustration.
- [ ] Button label không wrap; nội dung nút ≤ 3 từ.

**Minimalist**
- [ ] Mọi border đúng `1px #E7E5E1` (không dùng 2px trừ accent indicator).
- [ ] Shadow gần như bằng 0; chỉ dialog có elevation.
- [ ] Radius theo lock: 6 / 10 / 999 (badge) / 2 (progress).
- [ ] Whitespace đủ: section cách `Space.6`, panel padding `Space.5`.
- [ ] Chữ không đen tuyệt đối; body `#1C1B19`, secondary `#6B6863`.
- [ ] Icon cùng một family, cùng stroke width.
- [ ] Không pill cho button/card.
- [ ] Có đủ state: hover, focus, selected, disabled, submitted, empty, error.

**SRS**
- [ ] Không đồng hồ, không countdown, không "time left".
- [ ] Chỉ chấm khi bấm `Check answer`.
- [ ] Phản hồi hiển thị tại chỗ, không popup.
- [ ] Có `Câu x / Tổng` và không cho quay lại câu trước trong lượt.
- [ ] Import all-or-nothing được thể hiện rõ (nút disabled khi còn lỗi).
- [ ] Không thêm chức năng ngoài phạm vi (auth, sync, chart, streak, SRS).

---

## 11. Thứ tự triển khai giao diện đề xuất

1. `Tokens.axaml` + `Typography.axaml` + `Controls.axaml` (button, input, badge, inline message).
2. App shell + Subjects (kèm empty state) — xác nhận nhịp thị giác tổng thể.
3. Study screen (kể cả submitted state) — màn quan trọng nhất, chốt trước khi làm phần còn lại.
4. Study setup dialog + Summary.
5. Review.
6. Questions list + Question editor.
7. Import.
8. Keyboard map, focus ring, reduce-motion, DPI 125/150 audit.
