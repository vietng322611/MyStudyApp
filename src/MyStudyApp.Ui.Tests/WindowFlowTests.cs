using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.VisualTree;
using MyStudyApp.Automation;
using MyStudyApp.ViewModels;
using Xunit;

namespace MyStudyApp.Ui.Tests;

/// <summary>
/// E2E: dựng cửa sổ thật trên DB tạm, rồi bấm/gõ như người dùng.
/// </summary>
public sealed class WindowFlowTests
{
    [AvaloniaFact]
    public void App_boots_on_empty_database()
    {
        using var driver = SceneDriver.Boot();

        Assert.Equal("Subjects", driver.Shell.ActiveTab);
        Assert.True(driver.Shell.SubjectsPage.IsEmpty);
        Assert.Equal("0 subjects · 0 questions", driver.Shell.SubjectsPage.HeaderSummary);
        Assert.True(driver.HasButton("New subject"));
    }

    [AvaloniaFact]
    public void Creating_a_subject_from_the_inline_form_navigates_to_questions()
    {
        using var driver = SceneDriver.Boot();

        driver.ClickByContent("New subject");
        driver.Drain();
        Assert.True(driver.Shell.SubjectsPage.IsCreateFormOpen);

        driver.Type("NewSubjectBox", "Networking");
        driver.ClickByContent("Create");
        driver.Drain();

        Assert.Equal("Questions", driver.Shell.ActiveTab);
        Assert.Contains(driver.Services.Subjects.List(), s => s.Name == "Networking");
    }

    [AvaloniaFact]
    public void Duplicate_subject_name_is_rejected_inline()
    {
        using var driver = SceneDriver.Boot(s => SeedData.CreateEmptySubject(s, "Biology"));

        driver.ClickByContent("New subject");
        driver.Drain();
        driver.Type("NewSubjectBox", "Biology");
        driver.ClickByContent("Create");
        driver.Drain();

        Assert.Equal("Subjects", driver.Shell.ActiveTab);
        Assert.False(string.IsNullOrEmpty(driver.Shell.SubjectsPage.NewSubjectError));
        Assert.Single(driver.Services.Subjects.List());
    }

    [AvaloniaFact]
    public void Renaming_and_deleting_a_subject_round_trips()
    {
        using var driver = SceneDriver.Boot(s => SeedData.CreateEmptySubject(s, "Temp"));

        driver.Shell.SubjectsPage.BeginRenameCommand.Execute(driver.Shell.SubjectsPage.Subjects[0]);
        driver.Drain();
        Assert.True(driver.Shell.SubjectsPage.HasRenaming);

        driver.Type("RenameBox", "Renamed");
        driver.Shell.SubjectsPage.CommitRenameCommand.Execute(null);
        driver.Drain();
        Assert.Equal("Renamed", driver.Services.Subjects.List()[0].Name);

        driver.Shell.SubjectsPage.BeginDeleteCommand.Execute(driver.Shell.SubjectsPage.Subjects[0]);
        driver.Drain();
        Assert.True(driver.Shell.SubjectsPage.HasPendingDelete);

        driver.Shell.SubjectsPage.ConfirmDeleteCommand.Execute(null);
        driver.Drain();
        Assert.Empty(driver.Services.Subjects.List());
        Assert.True(driver.Shell.SubjectsPage.IsEmpty);
    }

    [AvaloniaFact]
    public void Searching_questions_filters_and_clears()
    {
        using var driver = SceneDriver.Boot(s =>
        {
            var (biology, _) = SeedData.CreateTwoSubjects(s);
            s.Questions.Add(biology, "What is a cell?", null, 1, "Unit", "Cell", "Organ", "Tissue");
        });

        driver.Shell.ShowQuestions();
        driver.Drain();
        var page = driver.Shell.QuestionsPage;
        Assert.Equal(3, page.Questions.Count);
        Assert.True(page.HasFilter == false);

        driver.Type("SearchBox", "cell");
        driver.Drain();
        Assert.Single(page.Questions);

        driver.Type("SearchBox", "zzz");
        driver.Drain();
        Assert.True(page.IsEmpty);

        driver.Type("SearchBox", string.Empty);
        driver.Drain();
        Assert.Equal(3, page.Questions.Count);
    }

    [AvaloniaFact]
    public void Selecting_questions_then_bulk_deleting_removes_only_the_ticked_rows()
    {
        using var driver = SceneDriver.Boot(s =>
        {
            var (biology, _) = SeedData.CreateTwoSubjects(s);
            s.Questions.Add(biology, "What is a cell?", null, 1, "Unit", "Cell", "Organ", "Tissue");
        });

        driver.Shell.ShowQuestions();
        driver.Drain();
        var page = driver.Shell.QuestionsPage;
        Assert.Equal(3, page.Questions.Count);
        Assert.False(page.HasSelection);

        // Checkbox dòng + header phải có thật trong visual tree.
        Assert.True(driver.Root.GetVisualDescendants().OfType<CheckBox>().Count() >= 4);

        // Header checkbox tick hết cả bảng.
        page.IsAllSelected = true;
        driver.Drain();
        Assert.True(page.HasSelection);
        Assert.Equal(3, page.SelectedCount);
        Assert.Equal("3 questions selected", page.SelectionSummary);

        // Bỏ tick một dòng rồi xoá 2 dòng còn lại.
        page.Questions[0].IsSelected = false;
        driver.Drain();
        Assert.Equal(2, page.SelectedCount);
        Assert.False(page.IsAllSelected);

        var keptId = page.Questions[0].QuestionId;
        page.BeginBulkDeleteCommand.Execute(null);
        driver.Drain();
        Assert.True(page.IsConfirmingBulkDelete);

        page.ConfirmBulkDeleteCommand.Execute(null);
        driver.Drain();

        Assert.Single(page.Questions);
        Assert.Equal(keptId, page.Questions[0].QuestionId);
        Assert.False(page.HasSelection);
    }

    [AvaloniaFact]
    public void Bulk_deleting_subjects_removes_their_questions()
    {
        using var driver = SceneDriver.Boot(s =>
        {
            var (biology, chemistry) = SeedData.CreateTwoSubjects(s);
            s.Questions.Add(biology, "Bio?", null, 0, "A", "B", "C", "D");
            s.Questions.Add(chemistry, "Chem?", null, 0, "A", "B", "C", "D");
        });

        var subjects = driver.Shell.SubjectsPage;
        driver.Drain();
        Assert.Equal(2, subjects.Subjects.Count);

        // Checkbox phải thực sự được dựng trong cây visual (1 header + 1 mỗi dòng),
        // nếu không thì tính năng chỉ nằm trong VM còn người dùng không thấy gì.
        Assert.True(driver.Root.GetVisualDescendants().OfType<CheckBox>().Count() >= 3);

        // Tick cả bảng bằng checkbox header rồi xoá hàng loạt.
        subjects.IsAllSelected = true;
        driver.Drain();
        Assert.Equal(2, subjects.SelectedCount);
        Assert.Equal("2 subjects selected", subjects.SelectionSummary);

        subjects.BeginBulkDeleteCommand.Execute(null);
        driver.Drain();
        Assert.True(subjects.IsConfirmingBulkDelete);

        subjects.ConfirmBulkDeleteCommand.Execute(null);
        driver.Drain();

        Assert.Empty(driver.Services.Subjects.List());
        Assert.Empty(driver.Services.Catalog.ListQuestions(null, null));
        Assert.True(subjects.IsEmpty);
    }

    [AvaloniaFact]
    public void Exporting_ticked_questions_writes_only_those_rows()
    {
        using var driver = SceneDriver.Boot(s =>
        {
            var (biology, chemistry) = SeedData.CreateTwoSubjects(s);
            s.Questions.Add(biology, "Cell?", "Unit of life", 0, "A", "B", "C", "D");
            s.Questions.Add(chemistry, "Atom?", null, 1, "A", "B", "C", "D");
        });

        driver.Shell.ShowQuestions();
        driver.Drain();
        var page = driver.Shell.QuestionsPage;
        Assert.Equal(4, page.Questions.Count);

        IReadOnlyList<string[]>? captured = null;
        page.ExportHandler = (rows, _) =>
        {
            captured = rows;
            return Task.CompletedTask;
        };

        // Tick đúng 2 câu (khác môn) rồi xuất: file phải có header + 2 dòng.
        var chemistry = page.Questions.First(q => q.Content == "What is H2O?");
        var biology = page.Questions.First(q => q.Content == "Cell?");
        chemistry.IsSelected = true;
        biology.IsSelected = true;
        driver.Drain();

        page.ExportSelectedCommand.Execute(null);
        driver.Drain();

        Assert.NotNull(captured);
        Assert.Equal(3, captured!.Count);
        Assert.Equal("Subject", captured[0][0]);
        Assert.Equal(new[] { "Cell?", "What is H2O?" }, captured.Skip(1).Select(r => r[1]).OrderBy(c => c));
        Assert.Equal(new[] { "Biology", "Chemistry" }, captured.Skip(1).Select(r => r[0]).OrderBy(c => c));
        Assert.Equal("Exported 2 question(s).", page.ExportMessage);
    }

    [AvaloniaFact]
    public void Question_editor_validates_then_saves()
    {
        using var driver = SceneDriver.Boot(s => SeedData.CreateEmptySubject(s, "Biology"));

        driver.Shell.ShowQuestionEditor(null, null);
        driver.Drain();
        var editor = (ViewModels.QuestionEditorViewModel)driver.Shell.CurrentPage;
        Assert.True(editor.IsNew);
        Assert.Equal("New question", editor.Title);

        // Lưu khi form rỗng phải báo lỗi inline, không được rời màn.
        editor.SaveCommand.Execute(null);
        driver.Drain();
        Assert.True(driver.Shell.CurrentPage is ViewModels.QuestionEditorViewModel);
        Assert.False(string.IsNullOrEmpty(editor.ContentError));

        driver.Type("QuestionContentBox", "Which organ produces insulin?");
        editor.OptionRows[0].Content = "Pancreas";
        editor.OptionRows[1].Content = "Liver";
        editor.OptionRows[2].Content = "Kidney";
        editor.OptionRows[3].Content = "Spleen";
        editor.SetCorrectCommand.Execute("0");
        driver.Drain();

        editor.SaveCommand.Execute(null);
        driver.Drain();

        Assert.Equal("Questions", driver.Shell.ActiveTab);
        Assert.Single(driver.Shell.QuestionsPage.Questions);
        Assert.Contains("Pancreas", driver.Shell.QuestionsPage.Questions[0].CorrectSummary);
    }

    [AvaloniaFact]
    public void Study_session_runs_from_setup_to_summary_and_review()
    {
        using var driver = SceneDriver.Boot(s => SeedData.CreateBiology(s));
        var subject = driver.Services.Subjects.List()[0];

        driver.Shell.ShowStudy(subject.SubjectId, subject.Name);
        driver.Drain();
        var study = (ViewModels.StudyViewModel)driver.Shell.CurrentPage;

        Assert.True(study.IsSetup);
        Assert.Equal("Study Biology", study.StudyTitle);
        driver.Click("StartButton");
        Assert.True(study.IsQuestion);

        var answered = 0;
        var guard = 0;
        while (study.IsQuestion && guard++ < 100)
        {
            // Trả lời bằng phím số, đúng tuyến keyboard của app.
            driver.SendKey(Key.D1);
            Assert.NotNull(study.SelectedOptionId);

            driver.Click("CheckButton");
            Assert.True(study.IsSubmitted);

            driver.Click("NextButton");
            answered++;
        }

        Assert.True(study.IsSummary, "Phải kết thúc ở Summary.");
        Assert.Equal(answered, study.SummaryTotal);
        Assert.Equal(study.SummaryTotal, study.SummaryCorrect + study.SummaryIncorrect);
    }

    [AvaloniaFact]
    public void Review_filters_and_returns_to_summary()
    {
        using var driver = SceneDriver.Boot(s => SeedData.CreateBiology(s));
        var subject = driver.Services.Subjects.List()[0];

        driver.Shell.ShowStudy(subject.SubjectId, subject.Name);
        driver.Drain();
        var study = (ViewModels.StudyViewModel)driver.Shell.CurrentPage;
        driver.Click("StartButton");

        var guard = 0;
        while (study.IsQuestion && guard++ < 100)
        {
            driver.SendKey(Key.D1);
            driver.Click("CheckButton");
            driver.Click("NextButton");
        }

        study.ReviewAnswersCommand.Execute(null);
        driver.Drain();
        var review = (ViewModels.ReviewViewModel)driver.Shell.CurrentPage;

        Assert.True(review.IsAllFilter);
        Assert.Equal(study.SummaryTotal, review.Items.Count);
        Assert.NotNull(review.Selected);

        review.SetFilterCommand.Execute("incorrect");
        driver.Drain();
        Assert.True(review.IsIncorrectFilter);
        Assert.Equal(study.SummaryIncorrect, review.Items.Count);

        review.SetFilterCommand.Execute("correct");
        driver.Drain();
        Assert.Equal(study.SummaryCorrect, review.Items.Count);

        review.SetFilterCommand.Execute("all");
        driver.Drain();
        review.MoveCommand.Execute("down");
        driver.Drain();
        Assert.Equal(2, review.Selected!.Index);

        review.BackCommand.Execute(null);
        driver.Drain();
        Assert.True(driver.Shell.CurrentPage is ViewModels.StudyViewModel { IsSummary: true });
    }

    [AvaloniaFact]
    public void Study_setup_reports_when_subject_has_no_questions()
    {
        using var driver = SceneDriver.Boot(s => SeedData.CreateEmptySubject(s, "Nothing"));
        var subject = driver.Services.Subjects.List()[0];

        driver.Shell.ShowStudy(subject.SubjectId, subject.Name);
        driver.Drain();
        var study = (ViewModels.StudyViewModel)driver.Shell.CurrentPage;

        Assert.True(study.HasNoQuestions);
        Assert.False(study.StartCommand.CanExecute(null));
    }

    [AvaloniaFact]
    public void Keyboard_shortcuts_switch_tabs_and_pages()
    {
        using var driver = SceneDriver.Boot();

        driver.SendKey(Key.D2, KeyModifiers.Control);
        Assert.Equal("Questions", driver.Shell.ActiveTab);

        driver.SendKey(Key.D3, KeyModifiers.Control);
        Assert.Equal("Import", driver.Shell.ActiveTab);

        driver.SendKey(Key.D1, KeyModifiers.Control);
        Assert.Equal("Subjects", driver.Shell.ActiveTab);

        driver.SendKey(Key.N, KeyModifiers.Control);
        Assert.True(driver.Shell.CurrentPage is ViewModels.QuestionEditorViewModel);
    }

    [AvaloniaFact]
    public void Study_setup_enter_starts_the_session()
    {
        using var driver = SceneDriver.Boot(s => SeedData.CreateBiology(s));
        var subject = driver.Services.Subjects.List()[0];

        driver.Shell.ShowStudy(subject.SubjectId, subject.Name);
        driver.Drain();
        var study = (ViewModels.StudyViewModel)driver.Shell.CurrentPage;

        driver.SendKey(Key.Enter);
        Assert.True(study.IsQuestion);

        driver.SendKey(Key.Escape);
        Assert.Equal("Subjects", driver.Shell.ActiveTab);
    }

    [AvaloniaFact]
    public void Full_walkthrough_passes()
    {
        using var driver = SceneDriver.Boot(s => SeedData.CreateBiology(s));
        var steps = Walkthrough.Run(driver);
        Assert.Equal(Walkthrough.All.Count, steps.Count);
    }

    // Hồi quy: MaxWidth + HorizontalAlignment="Center" làm Grid co về đúng kích thước
    // nội dung, cột "*" sập về 0 và nút Next đè lên nhãn Correct/Incorrect.
    [AvaloniaFact]
    public void Study_footer_keeps_feedback_and_action_button_apart()
    {
        using var driver = SceneDriver.Boot(s => SeedData.CreateBiology(s));
        var subject = driver.Services.Subjects.List()[0];

        driver.Shell.ShowStudy(subject.SubjectId, subject.Name);
        driver.Drain();
        driver.Click("StartButton");

        // Trả lời để footer hiện nhãn Correct/Incorrect cạnh nút Next.
        driver.SendKey(Key.D1);
        var study = (ViewModels.StudyViewModel)driver.Shell.CurrentPage;
        Assert.NotNull(study.SelectedOptionId);
        driver.Click("CheckButton");
        Assert.True(study.ShowCorrectFeedback || study.ShowIncorrectFeedback);

        var footer = driver.Find<Grid>("FooterBar");
        var next = driver.Find<Button>("NextButton");

        Assert.True(footer.Bounds.Width > 600,
            $"Footer phải giãn hết bề ngang nội dung, thực tế {footer.Bounds.Width}.");

        var nextLeft = next.TranslatePoint(new Point(0, 0), footer)!.Value.X;
        Assert.True(nextLeft > footer.Bounds.Width / 2,
            $"Nút Next phải nằm ở nửa phải footer, thực tế x={nextLeft} trên {footer.Bounds.Width}.");
    }

    // Hồi quy: StudyView tự vẽ top bar riêng. Nếu top bar của shell vẫn hiện thì màn
    // Study có hai thanh chồng nhau, đúng lỗi người dùng báo.
    [AvaloniaFact]
    public void Study_hides_the_shell_top_bar()
    {
        using var driver = SceneDriver.Boot(s => SeedData.CreateBiology(s));
        var subject = driver.Services.Subjects.List()[0];

        Assert.True(driver.Shell.IsShellBarVisible, "Ngoài Study thì top bar của shell phải hiện.");
        Assert.True(driver.Find<Button>("SubjectsTabButton").IsEffectivelyVisible);

        driver.Shell.ShowStudy(subject.SubjectId, subject.Name);
        driver.Drain();

        // Setup là dialog phủ lên app: shell bar phải còn, nếu không phía trên scrim
        // sẽ là một dải xám trơn và mất hẳn chrome của ứng dụng.
        Assert.True(driver.Shell.IsShellBarVisible, "Màn Setup của Study phải giữ top bar của shell.");
        Assert.True(driver.Find<Button>("SubjectsTabButton").IsEffectivelyVisible,
            "Dialog Setup phải nằm trên ứng dụng còn nguyên top bar.");

        var study = (StudyViewModel)driver.Shell.CurrentPage;
        study.StartCommand.Execute(null);
        driver.Drain();

        Assert.False(driver.Shell.IsShellBarVisible, "Vào phiên làm bài phải ẩn top bar của shell.");
        Assert.False(driver.Find<Button>("SubjectsTabButton").IsEffectivelyVisible,
            "Ba tab không được hiện trong phiên Study.");

        driver.Shell.ShowSubjects();
        driver.Drain();
        Assert.True(driver.Find<Button>("SubjectsTabButton").IsEffectivelyVisible,
            "Rời Study phải trả lại top bar của shell.");
    }

    // Hồi quy: Avalonia trừ ScrollViewer.Padding khỏi vùng cuộn được nên phần đệm
    // dưới biến mất và dòng cuối bị cắt. Padding phải chuyển thành Margin của nội dung.
    [AvaloniaFact]
    public void Subjects_list_scrolls_until_the_last_row_is_fully_visible()
    {
        using var driver = SceneDriver.Boot(s =>
        {
            for (var i = 1; i <= 20; i++)
            {
                s.Subjects.Add($"Subject {i:00}");
            }
        });

        driver.Shell.ShowSubjects();
        driver.Drain();

        var table = driver.Find<ItemsControl>("SubjectsTable");
        var scroll = table.GetVisualAncestors().OfType<ScrollViewer>().First();
        scroll.ScrollToEnd();
        driver.Drain();

        var presenter = scroll.GetVisualDescendants().OfType<ScrollContentPresenter>().First();
        var last = table.GetVisualDescendants().OfType<Border>()
            .Last(b => b.Classes.Contains("row"));
        var bottom = last.TranslatePoint(new Point(0, last.Bounds.Height), presenter)!.Value.Y;

        Assert.True(bottom <= presenter.Viewport.Height + 0.5,
            $"Dòng cuối bị cắt: đáy={bottom}, viewport={presenter.Viewport.Height}, extent={presenter.Extent.Height}.");
    }
}
