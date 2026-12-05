using System.Collections.ObjectModel;
using MyStudyApp.Core.Models;
using MyStudyApp.Services;

namespace MyStudyApp.ViewModels;

/// <summary>Màn Questions: danh sách câu hỏi, tìm kiếm, mở editor.</summary>
public sealed class QuestionsViewModel : ViewModelBase
{
    private readonly AppServices _services;
    private readonly MainWindowViewModel _shell;

    private int? _subjectFilterId;
    private string _subjectFilterName = "All subjects";
    private string _searchText = string.Empty;
    private bool _isLoading;
    private SubjectFilterOption? _selectedOption;

    public QuestionsViewModel(AppServices services, MainWindowViewModel shell)
    {
        _services = services;
        _shell = shell;

        EditCommand = new RelayCommand<QuestionListItem>(item =>
        {
            if (item is not null)
            {
                OpenEditor(item.QuestionId);
            }
        });
        DeleteCommand = new RelayCommand<QuestionListItem>(item =>
        {
            if (item is not null)
            {
                Delete(item);
            }
        });
        NewQuestionCommand = new RelayCommand(() => OpenEditor(null));
        ClearFilterCommand = new RelayCommand(() => Load(null));
        ClearSearchCommand = new RelayCommand(() => SearchText = string.Empty);
        ImportCommand = new RelayCommand(() => _shell.ShowImport());
    }

    public ObservableCollection<QuestionListItem> Questions { get; } = new();

    /// <summary>Danh sách môn cho combo chuyển môn (kèm mục "All subjects").</summary>
    public ObservableCollection<SubjectFilterOption> SubjectOptions { get; } = new();

    /// <summary>Mục đang chọn trong combo chuyển môn.</summary>
    public SubjectFilterOption? SelectedSubjectOption
    {
        get => _selectedOption;
        set
        {
            if (SetProperty(ref _selectedOption, value) && value is not null && value.SubjectId != _subjectFilterId)
            {
                Load(value.SubjectId);
            }
        }
    }

    public string SubjectFilterName
    {
        get => _subjectFilterName;
        private set => SetProperty(ref _subjectFilterName, value);
    }

    public string SearchText
    {
        get => _searchText;
        set
        {
            if (SetProperty(ref _searchText, value))
            {
                OnPropertyChanged(nameof(HasSearch));
                Reload();
            }
        }
    }

    public bool IsLoading
    {
        get => _isLoading;
        private set => SetProperty(ref _isLoading, value);
    }

    public bool IsEmpty => Questions.Count == 0;

    public bool HasQuestions => Questions.Count > 0;

    public bool HasFilter => _subjectFilterId is not null;

    public bool HasSearch => !string.IsNullOrWhiteSpace(_searchText);

    /// <summary>Tiêu đề khối rỗng, đổi theo ngữ cảnh lọc hoặc tìm kiếm.</summary>
    public string EmptyTitle
    {
        get
        {
            if (HasSearch)
            {
                return "No questions match your search";
            }

            return HasFilter ? $"No questions in {SubjectFilterName}" : "No questions yet";
        }
    }

    /// <summary>Dòng gợi ý dưới tiêu đề khối rỗng.</summary>
    public string EmptyMessage
    {
        get
        {
            if (HasSearch)
            {
                return $"Nothing matched “{_searchText.Trim()}”. Try a shorter term or clear the search.";
            }

            return HasFilter
                ? "Add a question to this subject, or import a CSV or Excel file."
                : "Add a question, or import a CSV or Excel file with the template.";
        }
    }

    public RelayCommand<QuestionListItem> EditCommand { get; }

    public RelayCommand<QuestionListItem> DeleteCommand { get; }

    public RelayCommand NewQuestionCommand { get; }

    public RelayCommand ClearFilterCommand { get; }

    public RelayCommand ClearSearchCommand { get; }

    public RelayCommand ImportCommand { get; }

    public void Load(int? subjectId)
    {
        _subjectFilterId = subjectId;
        SubjectFilterName = subjectId is null
            ? "All subjects"
            : _services.Subjects.Get(subjectId.Value)?.Name ?? "Unknown subject";
        RefreshSubjectOptions();
        OnPropertyChanged(nameof(HasFilter));
        _searchText = string.Empty;
        OnPropertyChanged(nameof(SearchText));
        OnPropertyChanged(nameof(HasSearch));
        Reload();
    }

    /// <summary>Dựng lại danh sách môn cho combo, giữ nguyên mục đang chọn.</summary>
    private void RefreshSubjectOptions()
    {
        SubjectOptions.Clear();
        SubjectOptions.Add(new SubjectFilterOption(null, "All subjects"));
        foreach (var subject in _services.Subjects.List())
        {
            SubjectOptions.Add(new SubjectFilterOption(subject.SubjectId, subject.Name));
        }

        _selectedOption = SubjectOptions.FirstOrDefault(o => o.SubjectId == _subjectFilterId) ?? SubjectOptions[0];
        OnPropertyChanged(nameof(SelectedSubjectOption));
    }

    private void Reload()
    {
        IsLoading = true;
        try
        {
            Questions.Clear();
            foreach (var item in _services.Catalog.ListQuestions(_subjectFilterId, _searchText))
            {
                Questions.Add(item);
            }
        }
        finally
        {
            IsLoading = false;
            OnPropertyChanged(nameof(IsEmpty));
            OnPropertyChanged(nameof(HasQuestions));
            OnPropertyChanged(nameof(EmptyTitle));
            OnPropertyChanged(nameof(EmptyMessage));
            OnPropertyChanged(nameof(RowSummary));
        }
    }

    /// <summary>Dòng đếm dưới tiêu đề: "12 questions".</summary>
    public string RowSummary => Questions.Count == 1 ? "1 question" : $"{Questions.Count} questions";

    private void OpenEditor(int? questionId)
        => _shell.ShowQuestionEditor(questionId, _subjectFilterId);

    private void Delete(QuestionListItem item)
    {
        _services.Questions.Delete(item.QuestionId);
        Reload();
    }
}

/// <summary>Một mục trong combo chọn môn (SubjectId null = tất cả).</summary>
public sealed class SubjectFilterOption
{
    public SubjectFilterOption(int? subjectId, string name)
    {
        SubjectId = subjectId;
        Name = name;
    }

    public int? SubjectId { get; }

    public string Name { get; }

    public override string ToString() => Name;
}
