using Avalonia.Controls;
using Avalonia.Input;
using MyStudyApp.ViewModels;

namespace MyStudyApp.Automation;

/// <summary>
/// Kịch bản "đi một vòng toàn bộ cửa sổ": Subjects → tạo môn → Questions → editor → Study
/// (setup, trả lời từng câu, summary) → Review → Import. Dùng cho cả test E2E và cửa sổ dev
/// để hai bên chạy đúng cùng một đường.
/// </summary>
public static class Walkthrough
{
    /// <summary>Một bước của kịch bản: mô tả + hành động + assert.</summary>
    public sealed record Step(string Title, Action<SceneDriver> Run);

    /// <summary>Kịch bản đầy đủ, chạy tuần tự qua mọi màn.</summary>
    public static IReadOnlyList<Step> All { get; } = new List<Step>
    {
        new("Subjects: tạo môn mới", driver =>
        {
            driver.Shell.ShowSubjects();
            driver.Drain();
            Expect(driver.ClickByContent("New subject"), "Phải có nút [ New subject ].");
            Expect(driver.Shell.SubjectsPage.IsCreateFormOpen, "Form tạo môn phải mở.");

            driver.Type("NewSubjectBox", "Automation subject");
            driver.ClickByContent("Create");
            Expect(driver.Shell.ActiveTab == "Questions", "Tạo môn xong phải nhảy sang Questions.");
            Expect(
                driver.Services.Subjects.List().Any(s => s.Name == "Automation subject"),
                "Môn mới phải được lưu vào DB.");
        }),

        new("Questions: tìm kiếm rồi xoá tìm kiếm", driver =>
        {
            // Xem toàn bộ ngân hàng câu chứ không lọc riêng môn vừa tạo.
            driver.Shell.ShowQuestions(null);
            driver.Drain();
            var page = driver.Shell.QuestionsPage;
            Expect(page.Questions.Count > 0, "Cần ít nhất một câu trong DB để chạy bước tìm kiếm.");

            var total = page.Questions.Count;
            driver.Type("SearchBox", "zzz-no-such-question");
            Expect(page.Questions.Count == 0, "Tìm rác phải không còn dòng nào.");
            Expect(page.IsEmpty, "Màn Questions phải hiện empty state.");
            Expect(page.EmptyTitle == "No questions match your search", "Tiêu đề empty state phải theo ngữ cảnh tìm kiếm.");

            driver.Type("SearchBox", string.Empty);
            Expect(page.Questions.Count == total, "Xoá search phải trả lại đủ dòng.");
        }),

        new("Question editor: validate rồi lưu", driver =>
        {
            var subject = driver.Services.Subjects.List().First(s => s.Name == "Automation subject");
            driver.Shell.ShowQuestionEditor(null, subject.SubjectId);
            driver.Drain();
            var editor = (QuestionEditorViewModel)driver.Shell.CurrentPage;
            Expect(editor.IsNew, "Editor mở ở chế độ tạo mới.");

            // Lưu form rỗng → phải báo lỗi tại chỗ và ở lại màn editor.
            editor.SaveCommand.Execute(null);
            driver.Drain();
            Expect(driver.Shell.CurrentPage is QuestionEditorViewModel, "Lưu form rỗng phải bị chặn.");
            Expect(!string.IsNullOrEmpty(editor.ContentError), "Phải có lỗi ở ô nội dung.");

            driver.Type("QuestionContentBox", "Automation question?");
            for (var i = 0; i < editor.OptionRows.Count; i++)
            {
                editor.OptionRows[i].Content = $"Automation option {i + 1}";
            }

            editor.SelectCorrect(1);
            driver.Drain();
            Expect(editor.OptionRows[1].IsCorrect, "Đáp án đúng phải là B.");

            editor.SaveCommand.Execute(null);
            driver.Drain();
            Expect(driver.Shell.ActiveTab == "Questions", "Lưu xong phải về màn Questions.");
            Expect(
                driver.Shell.QuestionsPage.Questions.Any(q => q.Content == "Automation question?"),
                "Câu mới phải xuất hiện trong danh sách.");
        }),

        new("Study: setup và trả lời hết lượt", driver =>
        {
            var subject = driver.Services.Subjects.List().First(s => s.Name == "Automation subject");
            driver.Shell.ShowStudy(subject.SubjectId, subject.Name);
            driver.Drain();
            Expect(driver.Shell.CurrentPage is StudyViewModel, "Phải mở được màn Study.");

            var study = (StudyViewModel)driver.Shell.CurrentPage;
            Expect(study.IsSetup, "Màn Study phải bắt đầu ở bước setup.");
            Expect(study.HasQuestions, "Môn trong kịch bản phải có câu hỏi.");

            driver.SendKey(Key.Enter);
            Expect(study.IsQuestion, "Enter ở bước setup phải bắt đầu lượt học.");

            var answered = 0;
            var guard = 0;
            while (study.IsQuestion && guard++ < 500)
            {
                // Đi đúng tuyến bàn phím của app: 1-4 chọn đáp án, Enter là Check/Next.
                driver.SendKey(Key.D1);
                Expect(study.SelectedOptionId is not null, "Phím 1 phải chọn được đáp án A.");
                driver.SendKey(Key.Enter);
                Expect(study.IsSubmitted, "Enter lần một phải chấm câu.");
                driver.SendKey(Key.Enter);
                answered++;
            }

            Expect(guard < 500, "Vòng trả lời phải kết thúc.");
            Expect(study.IsSummary, "Trả lời hết phải sang Summary.");
            Expect(study.SummaryTotal == answered, "Tổng số câu ở Summary phải khớp số câu đã trả lời.");
            Expect(
                study.SummaryCorrect + study.SummaryIncorrect == study.SummaryTotal,
                "Đúng + sai phải bằng tổng.");
        }),

        new("Review: filter rồi quay lại summary", driver =>
        {
            var study = (StudyViewModel)driver.Shell.CurrentPage;
            Expect(study.IsSummary, "Bước Review phải chạy sau khi lượt học xong.");

            study.ReviewAnswersCommand.Execute(null);
            driver.Drain();
            Expect(driver.Shell.CurrentPage is ReviewViewModel, "Review answers phải mở màn Review.");

            var review = (ReviewViewModel)driver.Shell.CurrentPage;
            Expect(review.Items.Count == study.SummaryTotal, "Mặc định phải hiện toàn bộ câu.");
            Expect(review.HasSelection, "Phải chọn sẵn câu đầu tiên.");

            review.SetFilterCommand.Execute("incorrect");
            driver.Drain();
            Expect(review.IsIncorrectFilter, "Filter phải chuyển sang incorrect.");
            Expect(review.Items.Count == study.SummaryIncorrect, "Số câu sai phải khớp summary.");

            review.SetFilterCommand.Execute("correct");
            driver.Drain();
            Expect(review.IsCorrectFilter, "Filter phải chuyển sang correct.");
            Expect(review.Items.Count == study.SummaryCorrect, "Số câu đúng phải khớp summary.");

            review.SetFilterCommand.Execute("all");
            driver.Drain();
            Expect(review.IsAllFilter, "Filter phải quay về all.");

            review.BackCommand.Execute(null);
            driver.Drain();
            Expect(
                driver.Shell.CurrentPage is StudyViewModel { IsSummary: true },
                "Back to summary phải về đúng Summary của lượt vừa học.");
        }),

        new("Import: mở màn rồi quay lại", driver =>
        {
            driver.Shell.ShowImport();
            driver.Drain();
            Expect(driver.Shell.ActiveTab == "Import", "Tab phải là Import.");
            Expect(driver.TryFind<Border>("DropZone") is not null, "Màn Import phải có khung kéo-thả file.");

            driver.Shell.ShowSubjectsCommand.Execute(null);
            driver.Drain();
            Expect(driver.Shell.ActiveTab == "Subjects", "Phải quay lại được tab Subjects.");
            Expect(
                driver.Shell.SubjectsPage.Subjects.Any(row => row.Name == "Automation subject"),
                "Môn vừa tạo phải còn trong bảng.");
        })
    };

    /// <summary>Tên từng bước, theo đúng thứ tự chạy.</summary>
    public static IReadOnlyList<string> Titles { get; } = new List<string>
    {
        "Subjects: tạo môn mới",
        "Questions: tìm kiếm rồi xoá tìm kiếm",
        "Question editor: validate rồi lưu",
        "Study: setup và trả lời hết lượt",
        "Review: filter rồi quay lại summary",
        "Import: mở màn rồi quay lại"
    };

    /// <summary>Chạy toàn bộ kịch bản, trả về log từng bước.</summary>
    /// <param name="driver">Scene đang điều khiển.</param>
    /// <param name="report">Nhận từng dòng log ngay khi bước xong (cửa sổ dev hiển thị realtime).</param>
    public static IReadOnlyList<string> Run(SceneDriver driver, Action<string>? report = null)
    {
        var log = new List<string>();
        var index = 0;
        foreach (var step in All)
        {
            step.Run(driver);
            driver.Drain();
            var line = $"OK {Titles[index++]}";
            log.Add(line);
            report?.Invoke(line);
        }

        return log;
    }

    /// <summary>Assert nhẹ, ném lỗi kèm mô tả.</summary>
    public static void Expect(bool condition, string message)
    {
        if (!condition)
        {
            throw new InvalidOperationException("Walkthrough thất bại: " + message);
        }
    }
}
