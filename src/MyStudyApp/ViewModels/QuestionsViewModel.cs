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
    private bool _isConfirmingBulkDelete;
    private string? _exportMessage;
    private SubjectFilterOption? _selectedOption;

    public QuestionsViewModel(AppServices services, MainWindowViewModel shell)
    {
        _services = services;
        _shell = shell;

        EditCommand = new RelayCommand<QuestionRowViewModel>(row =>
        {
            if (row is not null)
            {
                OpenEditor(row.Item.QuestionId);
            }
        });
        DeleteCommand = new RelayCommand<QuestionRowViewModel>(row =>
        {
            if (row is not null)
            {
                Delete(row);
            }
        });
        NewQuestionCommand = new RelayCommand(() => OpenEditor(null));
        ClearFilterCommand = new RelayCommand(() => Load(null));
        ClearSearchCommand = new RelayCommand(() => SearchText = string.Empty);
        ImportCommand = new RelayCommand(() => _shell.ShowImport());
        ClearSelectionCommand = new RelayCommand(ClearSelection);
        ConfirmBulkDeleteCommand = new RelayCommand(ConfirmBulkDelete);
        CancelBulkDeleteCommand = new RelayCommand(() => IsConfirmingBulkDelete = false);
    }

    public ObservableCollection<QuestionRowViewModel> Questions { get; } = new();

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

    // ── Chọn nhiều dòng ────────────────────────────────────────────────────

    /// <summary>Các dòng đang được tick.</summary>
    public IReadOnlyList<QuestionRowViewModel> SelectedQuestions =>
        Questions.Where(q => q.IsSelected).ToList();

    public bool HasSelection => Questions.Any(q => q.IsSelected);

    public int SelectedCount => Questions.Count(q => q.IsSelected);

    public string SelectionSummary => SelectedCount == 1
        ? "1 question selected"
        : $"{SelectedCount} questions selected";

    /// <summary>Hộp xác nhận xoá hàng loạt đang mở.</summary>
    public bool IsConfirmingBulkDelete
    {
        get => _isConfirmingBulkDelete;
        private set => SetProperty(ref _isConfirmingBulkDelete, value);
    }

    public string BulkDeleteMessage => SelectedCount == 1
        ? "Delete 1 question? This cannot be undone."
        : $"Delete {SelectedCount} questions? This cannot be undone.";

    /// <summary>Thông báo sau khi xuất file thành công hoặc bị huỷ.</summary>
    public string? ExportMessage
    {
        get => _exportMessage;
        private set
        {
            if (SetProperty(ref _exportMessage, value))
            {
                OnPropertyChanged(nameof(HasExportMessage));
            }
        }
    }

    public bool HasExportMessage => !string.IsNullOrEmpty(_exportMessage);

    /// <summary>Handler lưu file do view gắn vào (VM không truy cập StorageProvider được).</summary>
    public Func<IReadOnlyList<string[]>, string, Task>? ExportHandler { get; set; }

    /// <summary>Dùng cho checkbox ở header: gán true/false là tick/bỏ tick cả bảng.</summary>
    public bool IsAllSelected
    {
        get => Questions.Count > 0 && Questions.All(q => q.IsSelected);
        set
        {
            foreach (var row in Questions)
            {
                row.IsSelected = value;
            }

            NotifySelection();
        }
    }

    public RelayCommand<QuestionRowViewModel> EditCommand { get; }

    public RelayCommand<QuestionRowViewModel> DeleteCommand { get; }

    public RelayCommand NewQuestionCommand { get; }

    public RelayCommand ClearFilterCommand { get; }

    public RelayCommand ClearSearchCommand { get; }

    public RelayCommand ImportCommand { get; }

    public RelayCommand ClearSelectionCommand { get; }

    public RelayCommand ConfirmBulkDeleteCommand { get; }

    public RelayCommand CancelBulkDeleteCommand { get; }

    /// <summary>Mở hộp xác nhận xoá các dòng đang tick.</summary>
    public RelayCommand BeginBulkDeleteCommand => _beginBulkDelete ??= new RelayCommand(() =>
    {
        ExportMessage = null;
        if (HasSelection)
        {
            IsConfirmingBulkDelete = true;
        }
    });

    /// <summary>Mở hộp thoại lưu để xuất các dòng đang tick.</summary>
    public RelayCommand ExportSelectedCommand => _exportSelected ??= new RelayCommand(ExportSelected);

    private RelayCommand? _beginBulkDelete;
    private RelayCommand? _exportSelected;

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
            foreach (var existing in Questions)
            {
                existing.PropertyChanged -= OnRowPropertyChanged;
            }

            Questions.Clear();
            foreach (var item in _services.Catalog.ListQuestions(_subjectFilterId, _searchText))
            {
                var row = new QuestionRowViewModel(item);
                row.PropertyChanged += OnRowPropertyChanged;
                Questions.Add(row);
            }

            IsConfirmingBulkDelete = false;
        }
        finally
        {
            IsLoading = false;
            OnPropertyChanged(nameof(IsEmpty));
            OnPropertyChanged(nameof(HasQuestions));
            OnPropertyChanged(nameof(EmptyTitle));
            OnPropertyChanged(nameof(EmptyMessage));
            OnPropertyChanged(nameof(RowSummary));
            NotifySelection();
        }
    }

    /// <summary>Checkbox của từng dòng bind trực tiếp nên VM phải nghe để cập nhật thanh bulk.</summary>
    private void OnRowPropertyChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(QuestionRowViewModel.IsSelected))
        {
            NotifySelection();
        }
    }

    /// <summary>Gọi sau khi đổi tick để các thuộc tính tổng hợp và trạng thái nút cập nhật.</summary>
    private void NotifySelection()
    {
        OnPropertyChanged(nameof(SelectedQuestions));
        OnPropertyChanged(nameof(HasSelection));
        OnPropertyChanged(nameof(SelectedCount));
        OnPropertyChanged(nameof(SelectionSummary));
        OnPropertyChanged(nameof(IsAllSelected));
        OnPropertyChanged(nameof(BulkDeleteMessage));
    }

    private void ClearSelection()
    {
        foreach (var row in Questions)
        {
            row.IsSelected = false;
        }

        IsConfirmingBulkDelete = false;
        NotifySelection();
    }

    private void ConfirmBulkDelete()
    {
        var selected = SelectedQuestions;
        IsConfirmingBulkDelete = false;
        if (selected.Count == 0)
        {
            return;
        }

        _services.Questions.DeleteMany(selected.Select(q => q.Item.QuestionId).ToList());
        Reload();
    }

    private void ExportSelected()
    {
        ExportMessage = null;
        var selected = SelectedQuestions;
        if (selected.Count == 0)
        {
            return;
        }

        Export(selected);
    }

    /// <summary>Xuất đúng các câu đã tick, giữ tên môn để file import lại được.</summary>
    private void Export(IReadOnlyList<QuestionRowViewModel> selected)
    {
        ExportMessage = null;
        if (ExportHandler is null)
        {
            ExportMessage = "Export is not available in this window.";
            return;
        }

        try
        {
            var names = selected
                .GroupBy(q => q.Item.SubjectId)
                .ToDictionary(g => g.Key, g => g.First().Item.SubjectName);
            var questions = _services.Catalog.GetQuestions(selected.Select(q => q.QuestionId).ToList());
            var rows = Data.Export.QuestionExporter.BuildRows(questions, names);
            _ = RunExportAsync(rows, $"questions-{DateTime.Now:yyyyMMdd}", rows.Count - 1);
        }
        catch (Exception ex)
        {
            ExportMessage = ex.Message;
        }
    }

    private async Task RunExportAsync(IReadOnlyList<string[]> rows, string suggestedName, int questionCount)
    {
        try
        {
            await ExportHandler!(rows, suggestedName);
            ExportMessage = $"Exported {questionCount} question(s).";
        }
        catch (Exception ex)
        {
            ExportMessage = ex.Message;
        }
    }

    /// <summary>Dòng đếm dưới tiêu đề: "12 questions".</summary>
    public string RowSummary => Questions.Count == 1 ? "1 question" : $"{Questions.Count} questions";

    private void OpenEditor(int? questionId)
        => _shell.ShowQuestionEditor(questionId, _subjectFilterId);

    private void Delete(QuestionRowViewModel row)
    {
        _services.Questions.Delete(row.Item.QuestionId);
        Reload();
    }
}

/// <summary>Một dòng trong bảng Questions: bọc model để giữ trạng thái tick của dòng.</summary>
public sealed class QuestionRowViewModel : ViewModelBase
{
    private bool _isSelected;

    public QuestionRowViewModel(QuestionListItem item)
    {
        Item = item;
    }

    public QuestionListItem Item { get; }

    public int QuestionId => Item.QuestionId;

    public string Content => Item.Content;

    public string StatusText => Item.StatusText;

    public string CorrectSummary => Item.CorrectSummary;

    public bool IsCorrect => Item.IsCorrect;

    public bool IsIncorrect => Item.IsIncorrect;

    public bool IsUnanswered => Item.IsUnanswered;

    public bool HasStatusBadge => Item.HasStatusBadge;

    /// <summary>Tick chọn dòng cho thao tác hàng loạt (xoá).</summary>
    public bool IsSelected
    {
        get => _isSelected;
        set => SetProperty(ref _isSelected, value);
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
