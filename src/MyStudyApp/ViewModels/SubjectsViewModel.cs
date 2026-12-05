using System.Collections.ObjectModel;
using MyStudyApp.Core.Models;
using MyStudyApp.Core.Study;
using MyStudyApp.Services;

namespace MyStudyApp.ViewModels;

/// <summary>Màn Subjects: bảng môn học + tạo môn mới.</summary>
public sealed class SubjectsViewModel : ViewModelBase
{
    private readonly AppServices _services;
    private readonly MainWindowViewModel _shell;

    private string _newSubjectName = string.Empty;
    private string? _newSubjectError;
    private string? _loadError;
    private bool _isCreating;
    private bool _isCreateFormOpen;
    private SubjectRowViewModel? _renaming;
    private string _renameText = string.Empty;
    private string? _renameError;
    private SubjectRowViewModel? _pendingDelete;
    private string? _exportMessage;
    private bool _isConfirmingBulkDelete;

    public SubjectsViewModel(AppServices services, MainWindowViewModel shell)
    {
        _services = services;
        _shell = shell;

        StudyCommand = new RelayCommand<SubjectRowViewModel>(row =>
        {
            if (row is null)
            {
                return;
            }

            if (row.HasQuestions)
            {
                _shell.ShowStudy(row.SubjectId, row.Name);
            }
            else
            {
                _shell.ShowQuestions(row.SubjectId);
            }
        });

        AddQuestionsCommand = new RelayCommand<SubjectRowViewModel>(row => _shell.ShowQuestions(row?.SubjectId));
        OpenQuestionsCommand = new RelayCommand<SubjectRowViewModel>(row => _shell.ShowQuestions(row?.SubjectId));
        CreateSubjectCommand = new RelayCommand(CreateSubject);
        RetryCommand = new RelayCommand(Reload);
        OpenCreateFormCommand = new RelayCommand(OpenCreateForm);
        CloseCreateFormCommand = new RelayCommand(CloseCreateForm);
        BeginRenameCommand = new RelayCommand<SubjectRowViewModel>(BeginRename);
        CommitRenameCommand = new RelayCommand(CommitRename);
        CancelRenameCommand = new RelayCommand(CancelRename);
        BeginDeleteCommand = new RelayCommand<SubjectRowViewModel>(BeginDelete);
        ConfirmDeleteCommand = new RelayCommand(ConfirmDelete);
        CancelDeleteCommand = new RelayCommand(CancelDelete);
        ClearSelectionCommand = new RelayCommand(ClearSelection);
        ConfirmBulkDeleteCommand = new RelayCommand(ConfirmBulkDelete);
        CancelBulkDeleteCommand = new RelayCommand(() => IsConfirmingBulkDelete = false);

        Reload();
    }

    public ObservableCollection<SubjectRowViewModel> Subjects { get; } = new();

    public string NewSubjectName
    {
        get => _newSubjectName;
        set
        {
            if (SetProperty(ref _newSubjectName, value))
            {
                NewSubjectError = null;
            }
        }
    }

    public string? NewSubjectError
    {
        get => _newSubjectError;
        private set => SetProperty(ref _newSubjectError, value);
    }

    public string? LoadError
    {
        get => _loadError;
        private set
        {
            if (SetProperty(ref _loadError, value))
            {
                OnPropertyChanged(nameof(HasLoadError));
            }
        }
    }

    public bool HasLoadError => LoadError is not null;

    public bool IsEmpty => Subjects.Count == 0;

    public bool IsCreating
    {
        get => _isCreating;
        private set => SetProperty(ref _isCreating, value);
    }

    /// <summary>Hiện form tạo môn ngay dưới tiêu đề (nút [ New subject ]).</summary>
    public bool IsCreateFormOpen
    {
        get => _isCreateFormOpen;
        private set => SetProperty(ref _isCreateFormOpen, value);
    }

    /// <summary>Dòng tổng kết cuối trang: "Total: 168 questions across 3 subjects".</summary>
    public string Footer
    {
        get
        {
            var subjects = Subjects.Count;
            var questions = Subjects.Sum(row => row.TotalQuestions);
            var subjectText = subjects == 1 ? "1 subject" : $"{subjects} subjects";
            var questionText = questions == 1 ? "1 question" : $"{questions} questions";
            return $"Total: {questionText} across {subjectText}";
        }
    }

    /// <summary>Dòng phụ dưới tiêu đề: "3 subjects · 168 questions".</summary>
    public string HeaderSummary
    {
        get
        {
            var subjects = Subjects.Count;
            var questions = Subjects.Sum(row => row.TotalQuestions);
            var subjectText = subjects == 1 ? "1 subject" : $"{subjects} subjects";
            var questionText = questions == 1 ? "1 question" : $"{questions} questions";
            return $"{subjectText} · {questionText}";
        }
    }

    public SubjectRowViewModel? Renaming
    {
        get => _renaming;
        private set
        {
            var previous = _renaming;
            if (SetProperty(ref _renaming, value))
            {
                previous?.SetRenaming(false);
                value?.SetRenaming(true);
                OnPropertyChanged(nameof(HasRenaming));
            }
        }
    }

    /// <summary>Có dòng nào đang trong chế độ đổi tên hay không.</summary>
    public bool HasRenaming => _renaming is not null;

    public string RenameText
    {
        get => _renameText;
        set
        {
            if (SetProperty(ref _renameText, value))
            {
                RenameError = null;
            }
        }
    }

    public string? RenameError
    {
        get => _renameError;
        private set => SetProperty(ref _renameError, value);
    }

    public SubjectRowViewModel? PendingDelete
    {
        get => _pendingDelete;
        private set
        {
            if (SetProperty(ref _pendingDelete, value))
            {
                OnPropertyChanged(nameof(HasPendingDelete));
                OnPropertyChanged(nameof(DeleteMessage));
            }
        }
    }

    public bool HasPendingDelete => PendingDelete is not null;

    public string DeleteMessage => PendingDelete is null
        ? string.Empty
        : PendingDelete.HasQuestions
            ? $"This also deletes {PendingDelete.TotalQuestions} question(s) in {PendingDelete.Name}. This cannot be undone."
            : $"This removes {PendingDelete.Name}. This cannot be undone.";

    // ── Chọn nhiều dòng ────────────────────────────────────────────────────

    /// <summary>Các dòng đang được tick.</summary>
    public IReadOnlyList<SubjectRowViewModel> SelectedSubjects =>
        Subjects.Where(s => s.IsSelected).ToList();

    public bool HasSelection => Subjects.Any(s => s.IsSelected);

    public int SelectedCount => Subjects.Count(s => s.IsSelected);

    public string SelectionSummary => SelectedCount == 1
        ? "1 subject selected"
        : $"{SelectedCount} subjects selected";

    /// <summary>Hộp xác nhận xoá hàng loạt đang mở.</summary>
    public bool IsConfirmingBulkDelete
    {
        get => _isConfirmingBulkDelete;
        set
        {
            if (SetProperty(ref _isConfirmingBulkDelete, value))
            {
                OnPropertyChanged(nameof(BulkDeleteMessage));
            }
        }
    }

    public string BulkDeleteMessage
    {
        get
        {
            var selected = SelectedSubjects;
            var questions = selected.Sum(s => s.TotalQuestions);
            var subjectText = selected.Count == 1 ? "1 subject" : $"{selected.Count} subjects";
            var questionText = questions == 1 ? "1 question" : $"{questions} questions";
            return $"Delete {subjectText} and {questionText}? This cannot be undone.";
        }
    }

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

    public RelayCommand<SubjectRowViewModel> StudyCommand { get; }

    public RelayCommand<SubjectRowViewModel> AddQuestionsCommand { get; }

    public RelayCommand<SubjectRowViewModel> OpenQuestionsCommand { get; }

    public RelayCommand CreateSubjectCommand { get; }

    public RelayCommand RetryCommand { get; }

    public RelayCommand OpenCreateFormCommand { get; }

    public RelayCommand CloseCreateFormCommand { get; }

    public RelayCommand<SubjectRowViewModel> BeginRenameCommand { get; }

    public RelayCommand CommitRenameCommand { get; }

    public RelayCommand CancelRenameCommand { get; }

    public RelayCommand<SubjectRowViewModel> BeginDeleteCommand { get; }

    public RelayCommand ConfirmDeleteCommand { get; }

    public RelayCommand CancelDeleteCommand { get; }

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

    /// <summary>Dùng cho checkbox ở header: gán true/false là tick/bỏ tick cả bảng.</summary>
    public bool IsAllSelected
    {
        get => Subjects.Count > 0 && Subjects.All(s => s.IsSelected);
        set => SelectAll(value);
    }

    private void SelectAll(bool select)
    {
        foreach (var row in Subjects)
        {
            row.IsSelected = select;
        }

        NotifySelection();
    }

    private RelayCommand? _beginBulkDelete;
    private RelayCommand? _exportSelected;

    public void Reload()
    {
        try
        {
            LoadError = null;
            Renaming = null;
            foreach (var existing in Subjects)
            {
                existing.PropertyChanged -= OnRowPropertyChanged;
            }

            Subjects.Clear();
            foreach (var stats in _services.Catalog.ListSubjectStats())
            {
                var row = new SubjectRowViewModel(stats, BeginRename, BeginDelete, OnRowExport);
                row.PropertyChanged += OnRowPropertyChanged;
                Subjects.Add(row);
            }

            OnPropertyChanged(nameof(IsEmpty));
            OnPropertyChanged(nameof(Footer));
            OnPropertyChanged(nameof(HeaderSummary));
            NotifySelection();
        }
        catch (Exception ex)
        {
            LoadError = ex.Message;
            OnPropertyChanged(nameof(IsEmpty));
            OnPropertyChanged(nameof(Footer));
            OnPropertyChanged(nameof(HeaderSummary));
            NotifySelection();
        }
    }

    private void CreateSubject()
    {
        var name = NewSubjectName.Trim();
        var existing = _services.Catalog.ListSubjectStats().Select(s => s.Name).ToList();
        var result = QuestionValidator.ValidateSubjectNameUnique(name, existing);
        if (!result.IsValid)
        {
            NewSubjectError = result.FirstMessage(QuestionValidator.FieldSubjectName);
            return;
        }

        IsCreating = true;
        try
        {
            var id = _services.Subjects.Add(name);
            CloseCreateForm();
            Reload();
            _shell.ShowQuestions(id);
        }
        catch (Exception ex)
        {
            NewSubjectError = ex.Message;
        }
        finally
        {
            IsCreating = false;
        }
    }

    private void BeginRename(SubjectRowViewModel? row)
    {
        if (row is null)
        {
            return;
        }

        RenameText = row.Name;
        RenameError = null;
        Renaming = row;
    }

    private void OpenCreateForm()
    {
        NewSubjectName = string.Empty;
        NewSubjectError = null;
        IsCreateFormOpen = true;
    }

    private void CloseCreateForm()
    {
        IsCreateFormOpen = false;
        NewSubjectName = string.Empty;
        NewSubjectError = null;
    }

    private void CommitRename()
    {
        if (Renaming is null)
        {
            return;
        }

        var name = RenameText.Trim();
        var others = _services.Catalog
            .ListSubjectStats()
            .Where(s => s.SubjectId != Renaming.SubjectId)
            .Select(s => s.Name)
            .ToList();
        var result = QuestionValidator.ValidateSubjectNameUnique(name, others);
        if (!result.IsValid)
        {
            RenameError = result.FirstMessage(QuestionValidator.FieldSubjectName);
            return;
        }

        try
        {
            _services.Subjects.Rename(Renaming.SubjectId, name);
            Renaming = null;
            Reload();
        }
        catch (Exception ex)
        {
            RenameError = ex.Message;
        }
    }

    private void CancelRename()
    {
        Renaming = null;
        RenameError = null;
    }

    private void BeginDelete(SubjectRowViewModel? row) => PendingDelete = row;

    private void OnRowExport(SubjectRowViewModel row) => Export(new List<SubjectRowViewModel> { row });

    /// <summary>Checkbox của từng dòng bind trực tiếp nên VM phải nghe để cập nhật thanh bulk.</summary>
    private void OnRowPropertyChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(SubjectRowViewModel.IsSelected))
        {
            NotifySelection();
        }
    }

    private void CancelDelete() => PendingDelete = null;

    private void ClearSelection()
    {
        foreach (var row in Subjects)
        {
            row.IsSelected = false;
        }

        IsConfirmingBulkDelete = false;
        NotifySelection();
    }

    /// <summary>Gọi sau khi đổi tick để các thuộc tính tổng hợp và trạng thái nút cập nhật.</summary>
    private void NotifySelection()
    {
        OnPropertyChanged(nameof(SelectedSubjects));
        OnPropertyChanged(nameof(HasSelection));
        OnPropertyChanged(nameof(SelectedCount));
        OnPropertyChanged(nameof(SelectionSummary));
        OnPropertyChanged(nameof(IsAllSelected));
    }

    private void ConfirmBulkDelete()
    {
        var selected = SelectedSubjects;
        if (selected.Count == 0)
        {
            IsConfirmingBulkDelete = false;
            return;
        }

        try
        {
            _services.Subjects.DeleteMany(selected.Select(s => s.SubjectId).ToList());
            IsConfirmingBulkDelete = false;
            Reload();
        }
        catch (Exception ex)
        {
            LoadError = ex.Message;
            IsConfirmingBulkDelete = false;
            Reload();
        }
    }

    private void ExportSelected()
    {
        ExportMessage = null;
        var selected = SelectedSubjects;
        if (selected.Count == 0)
        {
            return;
        }

        Export(selected);
    }

    private void Export(IReadOnlyList<SubjectRowViewModel> selected)
    {
        ExportMessage = null;
        if (ExportHandler is null)
        {
            ExportMessage = "Export is not available in this window.";
            return;
        }

        try
        {
            var subjectIds = selected.Select(s => s.SubjectId).ToList();
            var questionIds = _services.Catalog.ListQuestionIdsBySubjects(subjectIds);
            if (questionIds.Count == 0)
            {
                ExportMessage = "The selected subjects have no questions to export yet.";
                return;
            }

            var names = selected.ToDictionary(s => s.SubjectId, s => s.Name);
            var questions = _services.Catalog.GetQuestions(questionIds);
            var rows = Data.Export.QuestionExporter.BuildRows(questions, names);
            var count = questionIds.Count;
            _ = RunExportAsync(rows, $"questions-{DateTime.Now:yyyyMMdd}", count, selected.Count);
        }
        catch (Exception ex)
        {
            ExportMessage = ex.Message;
        }
    }

    private async Task RunExportAsync(IReadOnlyList<string[]> rows, string suggestedName, int questionCount, int subjectCount)
    {
        try
        {
            await ExportHandler!(rows, suggestedName);
            ExportMessage = $"Exported {questionCount} question(s) from {subjectCount} subject(s).";
        }
        catch (Exception ex)
        {
            ExportMessage = ex.Message;
        }
    }

    private void ConfirmDelete()
    {
        if (PendingDelete is null)
        {
            return;
        }

        try
        {
            _services.Subjects.Delete(PendingDelete.SubjectId);
            PendingDelete = null;
            Reload();
        }
        catch (Exception ex)
        {
            LoadError = ex.Message;
            PendingDelete = null;
        }
    }
}

/// <summary>Một dòng trong bảng Subjects.</summary>
public sealed class SubjectRowViewModel : ViewModelBase
{
    private bool _isRenaming;
    private bool _isSelected;

    public SubjectRowViewModel(
        SubjectStats stats,
        Action<SubjectRowViewModel> rename,
        Action<SubjectRowViewModel> delete,
        Action<SubjectRowViewModel> export)
    {
        SubjectId = stats.SubjectId;
        Name = stats.Name;
        CorrectCount = stats.CorrectCount;
        IncorrectCount = stats.IncorrectCount;
        TotalQuestions = stats.TotalQuestions;

        RenameCommand = new RelayCommand(() => rename(this));
        DeleteCommand = new RelayCommand(() => delete(this));
        ExportCommand = new RelayCommand(() => export(this));
    }

    public int SubjectId { get; }

    public string Name { get; }

    public int CorrectCount { get; }

    public int IncorrectCount { get; }

    public string TotalText => TotalQuestions.ToString();

    public string CorrectText => HasQuestions ? CorrectCount.ToString() : "—";

    public string IncorrectText => HasQuestions ? IncorrectCount.ToString() : "—";

    public int TotalQuestions { get; }

    public bool HasQuestions => TotalQuestions > 0;

    public bool HasNoQuestions => !HasQuestions;

    public string ActionText => HasQuestions ? "Study" : "Add questions";

    /// <summary>Tick chọn dòng cho thao tác hàng loạt (xoá / xuất).</summary>
    public bool IsSelected
    {
        get => _isSelected;
        set => SetProperty(ref _isSelected, value);
    }

    /// <summary>Dòng đang trong chế độ đổi tên tại chỗ.</summary>
    public bool IsRenaming
    {
        get => _isRenaming;
        private set => SetProperty(ref _isRenaming, value);
    }

    public RelayCommand RenameCommand { get; }

    public RelayCommand DeleteCommand { get; }

    public RelayCommand ExportCommand { get; }

    internal void SetRenaming(bool value) => IsRenaming = value;
}
