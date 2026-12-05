using System.Windows.Input;
using Avalonia.Controls;
using MyStudyApp.Automation;
using MyStudyApp.Core.Models;
using MyStudyApp.Services;
using MyStudyApp.ViewModels;

namespace MyStudyApp.Dev;

/// <summary>Một scene trong danh sách chọn của cửa sổ dev: tên + lệnh chuyển tới scene đó.</summary>
public sealed class DevScene
{
    public DevScene(string title, Action action)
    {
        Title = title;
        Command = new RelayCommand(action);
    }

    public string Title { get; }

    public ICommand Command { get; }
}

/// <summary>
/// ViewModel của cửa sổ dev. Nó giữ một DB tạm + <see cref="MainWindowViewModel"/> thật, gắn
/// <see cref="SceneDriver"/> vào panel scene để bấm/gõ được như người dùng, và cho phép chạy
/// lần lượt <see cref="Walkthrough"/>. Toàn bộ nằm trong project test — app không tham chiếu.
/// </summary>
public sealed class DevViewModel : ViewModelBase, IDisposable
{
    private readonly Control _root;
    private readonly Window _keyTarget;

    private AppServices _services;
    private MainWindowViewModel _shell;
    private SceneDriver _driver;
    private string _databasePath;

    private string _stepTitle = string.Empty;
    private int _stepIndex;
    private DevScene? _selectedScene;

    /// <param name="root">Panel render app thật; driver tìm control theo x:Name trong panel này.</param>
    /// <param name="keyTarget">Cửa sổ nhận phím tắt.</param>
    /// <param name="databasePath">Đường dẫn DB tạm; bỏ trống để dùng một file mới trong thư mục cửa sổ dev.</param>
    public DevViewModel(Control root, Window keyTarget, string? databasePath = null)
    {
        _root = root ?? throw new ArgumentNullException(nameof(root));
        _keyTarget = keyTarget ?? throw new ArgumentNullException(nameof(keyTarget));
        _databasePath = databasePath
                        ?? Path.Combine(Path.GetTempPath(), "MyStudyApp.Dev", $"{Guid.NewGuid():N}.db");

        (_services, _shell, _driver) = Build();

        RunWalkthroughCommand = new RelayCommand(() => Guard("run all", RunWalkthrough));
        StepCommand = new RelayCommand(() => Guard("step", RunNextStep));
        ResetDataCommand = new RelayCommand(() => Guard("reset", ResetData));

        Scenes = new List<DevScene>
        {
            new("Subjects", () => Guard("subjects", ShowSubjectsScene)),
            new("Questions", () => Guard("questions", ShowQuestionsScene)),
            new("Question editor", () => Guard("editor", ShowEditorScene)),
            new("Study", () => Guard("study", ShowStudyScene)),
            new("Review", () => Guard("review", ShowReviewScene)),
            new("Import", () => Guard("import", ShowImportScene))
        };

        _selectedScene = Scenes[0];
    }

    /// <summary>Shell thật của app đang được chạy.</summary>
    public MainWindowViewModel Shell => _shell;

    public List<DevScene> Scenes { get; }

    /// <summary>Chọn scene trong ComboBox là nhảy thẳng tới scene đó.</summary>
    public DevScene? SelectedScene
    {
        get => _selectedScene;
        set
        {
            if (!SetProperty(ref _selectedScene, value) || value is null)
            {
                return;
            }

            value.Command.Execute(null);
        }
    }

    public string StepTitle
    {
        get => _stepTitle;
        private set => SetProperty(ref _stepTitle, value);
    }

    public RelayCommand RunWalkthroughCommand { get; }

    public RelayCommand StepCommand { get; }

    public RelayCommand ResetDataCommand { get; }

    /// <summary>Chạy hết hàng đợi UI để panel kịp cập nhật trước khi thao tác tiếp.</summary>
    public void Drain() => _driver.Drain();

    public void Dispose()
    {
        _driver.Dispose();
        _services.Dispose();
        TryDeleteDatabase();
    }

    // ---------- Scenes ----------

    private void ShowSubjectsScene()
    {
        _shell.ShowSubjects();
        Drain();
        StepTitle = "Subjects";
    }

    private void ShowQuestionsScene()
    {
        _shell.ShowQuestions(null);
        Drain();
        StepTitle = "Questions";
    }

    private void ShowEditorScene()
    {
        var subject = EnsureBiology();
        _shell.ShowQuestionEditor(null, subject.SubjectId);
        Drain();
        StepTitle = "Question editor";
    }

    private void ShowStudyScene()
    {
        var subject = EnsureBiology();
        _shell.ShowStudy(subject.SubjectId, subject.Name);
        Drain();
        StepTitle = "Study";
    }

    /// <summary>
    /// Review cần một lượt học đã xong, nên scene này chạy nhanh một lượt ngắn
    /// (chọn A → Check → Next) rồi mở màn Review.
    /// </summary>
    private void ShowReviewScene()
    {
        var subject = EnsureBiology();
        _shell.ShowStudy(subject.SubjectId, subject.Name);
        Drain();

        var study = (StudyViewModel)_shell.CurrentPage;
        study.StartCommand.Execute(null);
        Drain();

        var answered = 0;
        var guard = 0;
        while (study.IsQuestion && guard++ < 500)
        {
            study.SelectOptionCommand.Execute("A");
            study.CheckCommand.Execute(null);
            study.NextCommand.Execute(null);
            Drain();
            answered++;
        }

        study.ReviewAnswersCommand.Execute(null);
        Drain();
        StepTitle = $"Review ({answered} answered)";
    }

    private void ShowImportScene()
    {
        _shell.ShowImport();
        Drain();
        StepTitle = "Import";
    }

    // ---------- Walkthrough ----------

    /// <summary>Chạy cả kịch bản trên dữ liệu sạch, để lần nào cũng đi đúng một đường.</summary>
    private void RunWalkthrough()
    {
        ResetData();

        var lines = Walkthrough.Run(_driver);
        _stepIndex = Walkthrough.Titles.Count;
        StepTitle = $"Passed {lines.Count}/{Walkthrough.Titles.Count}";
    }

    /// <summary>Chạy đúng một bước kế tiếp của kịch bản.</summary>
    private void RunNextStep()
    {
        if (_stepIndex == 0)
        {
            ResetData();
        }

        if (_stepIndex >= Walkthrough.All.Count)
        {
            StepTitle = "Done. Press Step again to restart.";
            return;
        }

        var step = Walkthrough.All[_stepIndex];
        step.Run(_driver);
        Drain();

        _stepIndex++;
        StepTitle = $"OK - {step.Title} ({_stepIndex}/{Walkthrough.All.Count})";
    }

    // ---------- Hạ tầng ----------

    private void ResetData()
    {
        _driver.Dispose();
        _services.Dispose();
        Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
        TryDeleteDatabase();

        // Luôn dùng file mới: file cũ có thể còn bị SQLite giữ handle trên Windows.
        _databasePath = Path.Combine(Path.GetTempPath(), "MyStudyApp.Dev", $"{Guid.NewGuid():N}.db");

        (_services, _shell, _driver) = Build();

        _stepIndex = 0;
        OnPropertyChanged(nameof(Shell));
        StepTitle = "Reset.";
    }

    private (AppServices Services, MainWindowViewModel Shell, SceneDriver Driver) Build()
    {
        var directory = Path.GetDirectoryName(_databasePath);
        if (!string.IsNullOrEmpty(directory))
        {
            Directory.CreateDirectory(directory);
        }

        var services = AppServices.Create(_databasePath);
        SeedData.CreateBiology(services);
        SeedData.CreateEmptySubject(services, "Empty subject");

        var shell = new MainWindowViewModel(services);
        var driver = SceneDriver.Attach(services, shell, _root, _keyTarget);
        return (services, shell, driver);
    }

    private Subject EnsureBiology()
        => _services.Subjects.List().FirstOrDefault(s => s.Name == "Biology")
           ?? _services.Subjects.Get(SeedData.CreateBiology(_services).SubjectId)!;

    private void Guard(string label, Action action)
    {
        try
        {
            action();
        }
        catch (Exception ex)
        {
            StepTitle = $"FAIL - {label}: {ex.Message}";
        }
    }

    private void TryDeleteDatabase()
    {
        try
        {
            if (File.Exists(_databasePath))
            {
                File.Delete(_databasePath);
            }
        }
        catch (IOException)
        {
            // File tạm còn bị giữ: lần reset sau sẽ dọn.
        }
    }
}
