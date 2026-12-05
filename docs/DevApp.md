# Dev App (chỉ dùng khi phát triển)

Công cụ **chỉ dành cho dev**, không nằm trong app và không được ship.

## Vì sao tách riêng

- `src/MyStudyApp/MyStudyApp.csproj` chỉ tham chiếu `MyStudyApp.Core` + `MyStudyApp.Data`.
- `DevApp` và `Automation` là project **lá** (không project nào trong app tham chiếu ngược lại),
  nên `dotnet publish src/MyStudyApp` không kéo theo chúng.
- Muốn kiểm chứng: `Select-String -Path src/MyStudyApp/MyStudyApp.csproj -SimpleMatch ProjectReference`
  → chỉ thấy `Core` và `Data`.

## Các project

| Project | Vai trò | Ship? |
| --- | --- | --- |
| `MyStudyApp` | App thật | ✅ |
| `MyStudyApp.Core` / `.Data` | Domain + SQLite | ✅ |
| `MyStudyApp.Automation` | `SceneDriver` + `Walkthrough` + `SeedData` — điều khiển UI bằng code | ❌ |
| `MyStudyApp.Dev` | Cửa sổ để dev bấm tay | ❌ |
| `MyStudyApp.Ui.Tests` | xUnit headless E2E | ❌ |

## Chạy

```powershell
dotnet run --project src/MyStudyApp.Dev
```

Cửa sổ trông **giống hệt app thật**: cùng 1080×720, cùng top bar, cùng style. Chỉ khác một
thanh công cụ mỏng ở đáy.

### Thanh dưới

- **Scene** — ComboBox chọn scene: Subjects, Questions, Question editor, Study, Review, Import.
- **Run all** — reset dữ liệu rồi chạy hết 6 kịch bản walkthrough.
- **Step** — chạy đúng một bước kế tiếp.
- **Reset** — xoá DB tạm, tạo lại dữ liệu mẫu (Biology 4 câu + 1 môn rỗng).
- Nhãn bên phải — trạng thái bước hiện tại.

### Vùng app

App thật (`MainWindowViewModel` + views) render ngay trong cửa sổ. Bấm chuột và gõ phím
**trực tiếp trên đó** đều được — phím tắt dùng chung `ShellKeyRouter` với app thật nên hành vi
y hệt bản ship.

## 6 kịch bản walkthrough

1. `Subjects: tạo môn mới` — mở form inline, tạo môn, tự chuyển sang tab Questions.
2. `Questions: tìm kiếm rồi xoá tìm kiếm` — gõ rác → rỗng, xoá → khôi phục.
3. `Question editor: validate rồi lưu` — lưu rỗng bị chặn, điền đủ thì lưu được.
4. `Study: setup và trả lời hết lượt` — Enter để bắt đầu, `1`–`4` chọn đáp án, Enter để Check/Next tới summary.
5. `Review: filter rồi quay lại summary` — lọc incorrect/correct/all, Back về lại summary.
6. `Import: mở màn rồi quay lại` — kiểm tra dropzone rồi quay về Subjects.

## Dùng lại trong test

`SceneDriver` chạy được ở 2 chế độ:

```csharp
// Chế độ 1: tự dựng MainWindow + DB tạm, tự dọn dẹp.
using var driver = SceneDriver.Boot(SeedData.CreateBiology);

// Chế độ 2: gắn vào một root control có sẵn (cửa sổ dev, test).
var driver = SceneDriver.Attach(services, shell, rootControl, keyTargetWindow);
```

API: `Find<T>`, `TryFind<T>`, `Click`, `ClickByContent`, `HasButton`, `Type`, `ReadText`,
`SendKey`, `Drain`, `Dispose`.

## Test

```powershell
dotnet test src/MyStudyApp.Ui.Tests          # 23 test E2E (flow + seed + icon + cửa sổ dev)
dotnet test MyStudyApp.sln                   # toàn bộ: 55 core + 23 UI = 78
```
