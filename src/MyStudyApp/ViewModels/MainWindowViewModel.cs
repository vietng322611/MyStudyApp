using MyStudyApp.Services;
using MyStudyApp.ViewModels;

namespace MyStudyApp.ViewModels;

/// <summary>ViewModel gốc của cửa sổ: giữ 3 tab và trang con đang hiện.</summary>
public sealed class MainWindowViewModel : ViewModelBase
{
    private readonly AppServices _services;
    private ViewModelBase _currentPage;
    private string _activeTab = "Subjects";
    private StudyViewModel? _lastStudy;

    public MainWindowViewModel(AppServices services)
    {
        _services = services ?? throw new ArgumentNullException(nameof(services));
        SubjectsPage = new SubjectsViewModel(services, this);
        QuestionsPage = new QuestionsViewModel(services, this);
        ImportPage = new ImportViewModel(services, this);
        _currentPage = SubjectsPage;

        ShowSubjectsCommand = new RelayCommand(ShowSubjects);
        ShowQuestionsCommand = new RelayCommand(() => ShowQuestions(null));
        ShowImportCommand = new RelayCommand(ShowImport);
    }

    public RelayCommand ShowSubjectsCommand { get; }

    public RelayCommand ShowQuestionsCommand { get; }

    public RelayCommand ShowImportCommand { get; }

    public SubjectsViewModel SubjectsPage { get; }

    public QuestionsViewModel QuestionsPage { get; }

    public ImportViewModel ImportPage { get; }

    public ViewModelBase CurrentPage
    {
        get => _currentPage;
        private set
        {
            if (SetProperty(ref _currentPage, value))
            {
                OnPropertyChanged(nameof(IsShellBarVisible));
            }
        }
    }

    /// <summary>
    /// Màn Setup của Study là dialog phủ lên ứng dụng (scrim tối), nên top bar của
    /// shell vẫn phải hiện phía sau: nếu ẩn đi thì phần phía trên scrim là một dải
    /// xám trơn, trông như app bị mất chrome. Chỉ khi vào phiên làm bài thật
    /// (Question/Summary) mới ẩn tab, vì lúc đó StudyView tự vẽ top bar riêng.
    /// </summary>
    public bool IsShellBarVisible => _currentPage is not StudyViewModel study || study.IsSetup;

    /// <summary>Gọi khi StudyViewModel đổi stage để top bar của shell cập nhật theo.</summary>
    public void RefreshShellBar() => OnPropertyChanged(nameof(IsShellBarVisible));

    public string ActiveTab
    {
        get => _activeTab;
        private set
        {
            if (SetProperty(ref _activeTab, value))
            {
                OnPropertyChanged(nameof(IsSubjectsTab));
                OnPropertyChanged(nameof(IsQuestionsTab));
                OnPropertyChanged(nameof(IsImportTab));
            }
        }
    }

    public bool IsSubjectsTab => ActiveTab == "Subjects";

    public bool IsQuestionsTab => ActiveTab == "Questions";

    public bool IsImportTab => ActiveTab == "Import";

    public void ShowSubjects()
    {
        ActiveTab = "Subjects";
        SubjectsPage.Reload();
        CurrentPage = SubjectsPage;
    }

    public void ShowQuestions(int? subjectId = null)
    {
        ActiveTab = "Questions";
        QuestionsPage.Load(subjectId);
        CurrentPage = QuestionsPage;
    }

    public void ShowImport()
    {
        ActiveTab = "Import";
        CurrentPage = ImportPage;
    }

    /// <summary>Mở màn Study của một môn (không phải tab, là trang đẩy tạm).</summary>
    public void ShowStudy(int subjectId, string subjectName)
    {
        var study = new StudyViewModel(_services, this, subjectId, subjectName);
        _lastStudy = study;
        CurrentPage = study;
    }

    /// <summary>Mở màn Question Editor (trang đẩy tạm, không đổi tab đang active).</summary>
    public void ShowQuestionEditor(int? questionId, int? defaultSubjectId)
        => CurrentPage = new QuestionEditorViewModel(_services, this, questionId, defaultSubjectId);

    /// <summary>Mở màn Review Answers của lượt học vừa xong.</summary>
    public void ShowReview(MyStudyApp.Core.Study.StudySession session, string subjectName)
        => CurrentPage = new ReviewViewModel(this, session, subjectName);

    /// <summary>Quay lại màn Summary của lượt học vừa xong.</summary>
    public void ReturnToSummary()
    {
        if (_lastStudy is not null)
        {
            CurrentPage = _lastStudy;
            return;
        }

        ShowSubjects();
    }

    /// <summary>Quay lại danh sách câu hỏi (sau khi lưu editor).</summary>
    public void ReturnToQuestions(int? subjectId = null) => ShowQuestions(subjectId);

    /// <summary>Quay lại danh sách môn.</summary>
    public void ReturnToSubjects() => ShowSubjects();
}
