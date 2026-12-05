using System.Collections.ObjectModel;
using MyStudyApp.Data.Import;
using MyStudyApp.Services;

namespace MyStudyApp.ViewModels;

/// <summary>Màn Import: chọn file → preview + validate → import (all-or-nothing).</summary>
public sealed class ImportViewModel : ViewModelBase
{
    private readonly AppServices _services;
    private readonly MainWindowViewModel _shell;

    private string? _filePath;
    private string? _fileName;
    private string _statusMessage = "Choose a .csv or .xlsx file exported from the template.";
    private string? _error;
    private ImportPreview? _preview;
    private bool _isImporting;
    private string? _resultText;

    public ImportViewModel(AppServices services, MainWindowViewModel shell)
    {
        _services = services;
        _shell = shell;

        ImportCommand = new RelayCommand(DoImport, () => CanImport && !IsImporting);
        ClearCommand = new RelayCommand(ClearFile);
        BackCommand = new RelayCommand(() => _shell.ShowSubjects());
        ViewErrorsCommand = new RelayCommand(ShowErrorsOnly);
        ShowAllRowsCommand = new RelayCommand(() => RowsFilter = ImportRowsFilter.All);
        ShowValidRowsCommand = new RelayCommand(() => RowsFilter = ImportRowsFilter.ValidOnly);
        ShowErrorRowsCommand = new RelayCommand(() => RowsFilter = ImportRowsFilter.ErrorsOnly);
        ViewQuestionsCommand = new RelayCommand(() => _shell.ShowQuestions());
        ImportAnotherCommand = new RelayCommand(ClearFile);
        DownloadTemplateCommand = new RelayCommand(DownloadTemplate);
    }

    /// <summary>Bộ lọc preview: tất cả / chỉ dòng hợp lệ / chỉ dòng lỗi.</summary>
    public enum ImportRowsFilter
    {
        All,
        ValidOnly,
        ErrorsOnly
    }

    private ImportRowsFilter _rowsFilter = ImportRowsFilter.All;

    public ImportRowsFilter RowsFilter
    {
        get => _rowsFilter;
        private set
        {
            if (SetProperty(ref _rowsFilter, value))
            {
                OnPropertyChanged(nameof(IsAllRowsFilter));
                OnPropertyChanged(nameof(IsValidRowsFilter));
                OnPropertyChanged(nameof(IsErrorsRowsFilter));
                OnPropertyChanged(nameof(ShowValidList));
                OnPropertyChanged(nameof(ShowErrorList));
            }
        }
    }

    public bool IsAllRowsFilter => RowsFilter == ImportRowsFilter.All;

    public bool IsValidRowsFilter => RowsFilter == ImportRowsFilter.ValidOnly;

    public bool IsErrorsRowsFilter => RowsFilter == ImportRowsFilter.ErrorsOnly;

    public bool ShowValidList => !HasResult && (IsAllRowsFilter || IsValidRowsFilter);

    public bool ShowErrorList => !HasResult && (IsAllRowsFilter || IsErrorsRowsFilter);

    public string? FileName
    {
        get => _fileName;
        private set => SetProperty(ref _fileName, value);
    }

    public string? FilePath
    {
        get => _filePath;
        private set => SetProperty(ref _filePath, value);
    }

    public string StatusMessage
    {
        get => _statusMessage;
        private set => SetProperty(ref _statusMessage, value);
    }

    public string? Error
    {
        get => _error;
        private set
        {
            if (SetProperty(ref _error, value))
            {
                OnPropertyChanged(nameof(HasError));
            }
        }
    }

    public bool HasError => Error is not null;

    public ObservableCollection<ImportRowResult> PreviewRows { get; } = new();

    public ObservableCollection<ImportRowResult> ErrorRows { get; } = new();

    /// <summary>Môn sẽ được tạo mới hoặc dùng lại, kèm số câu mỗi môn.</summary>
    public ObservableCollection<ImportDestinationRow> DestinationRows { get; } = new();

    public bool HasDestinations => DestinationRows.Count > 0;

    public bool HasPreview => _preview is not null;

    public int TotalRows => _preview?.TotalRows ?? 0;

    public int ValidCount => _preview?.ValidCount ?? 0;

    public int ErrorCount => _preview?.ErrorCount ?? 0;

    public bool CanImport => _preview?.CanImport ?? false;

    public bool HasErrors => ErrorCount > 0;

    public string ImportHelperText => CanImport
        ? $"{ValidCount} rows ready to import."
        : HasErrors
            ? "Fix all errors before importing. Nothing is saved while errors remain."
            : string.Empty;

    public bool IsImporting
    {
        get => _isImporting;
        private set
        {
            if (SetProperty(ref _isImporting, value))
            {
                ImportCommand.RaiseCanExecuteChanged();
            }
        }
    }

    /// <summary>Kết quả sau khi import xong, thay cho khối Review.</summary>
    public string? ResultText
    {
        get => _resultText;
        private set
        {
            if (SetProperty(ref _resultText, value))
            {
                OnPropertyChanged(nameof(HasResult));
                OnPropertyChanged(nameof(ShowReview));
                OnPropertyChanged(nameof(HasPreview));
                OnPropertyChanged(nameof(ShowValidList));
                OnPropertyChanged(nameof(ShowErrorList));
            }
        }
    }

    public bool HasResult => ResultText is not null;

    /// <summary>Khối Review (bảng đếm, danh sách lỗi, preview) chỉ hiện khi chưa import xong.</summary>
    public bool ShowReview => HasPreview && !HasResult;

    public RelayCommand ImportCommand { get; }

    public RelayCommand ClearCommand { get; }

    public RelayCommand BackCommand { get; }

    public RelayCommand ViewErrorsCommand { get; }

    public RelayCommand ShowAllRowsCommand { get; }

    public RelayCommand ShowValidRowsCommand { get; }

    public RelayCommand ShowErrorRowsCommand { get; }

    public RelayCommand ViewQuestionsCommand { get; }

    public RelayCommand ImportAnotherCommand { get; }

    public RelayCommand DownloadTemplateCommand { get; }

    /// <summary>View gắn handler để mở hộp thoại lưu file template (VM không đụng tới StorageProvider).</summary>
    public Func<Task>? DownloadTemplateHandler { get; set; }

    private void DownloadTemplate()
    {
        var handler = DownloadTemplateHandler;
        if (handler is null)
        {
            Error = "Saving the template is not available in this window.";
            return;
        }

        _ = handler();
    }

    /// <summary>Đường dẫn + nội dung CSV mẫu, dùng cho handler lưu file.</summary>
    public static (string SuggestedFileName, string Content) BuildTemplate()
    {
        var rows = new[]
        {
            new[]
            {
                "Subject", "Question", "OptionA", "OptionB", "OptionC", "OptionD", "CorrectOption", "Explanation"
            },
            new[]
            {
                "Biology",
                "Which organ produces insulin?",
                "Liver",
                "Pancreas",
                "Kidney",
                "Spleen",
                "B",
                "Beta cells of the pancreatic islets release insulin."
            }
        };

        return ("questions-template.csv", Data.Import.CsvParser.Write(rows));
    }

    /// <summary>Nạp file CSV/XLSX từ đường dẫn (dùng cả cho drag & drop lẫn nút chọn file).</summary>
    public void LoadFile(string path)
    {
        Error = null;
        ResultText = null;
        try
        {
            FilePath = path;
            FileName = Path.GetFileName(path);
            _preview = QuestionImporter.Read(path);
            PopulatePreview();
        }
        catch (Exception ex)
        {
            _preview = null;
            Error = ex.Message;
            PopulatePreview();
        }
    }

    private void PopulatePreview()
    {
        PreviewRows.Clear();
        ErrorRows.Clear();
        DestinationRows.Clear();
        if (_preview is not null)
        {
            foreach (var row in _preview.Rows.Where(r => r.IsValid))
            {
                PreviewRows.Add(row);
            }

            foreach (var row in _preview.Rows.Where(r => !r.IsValid))
            {
                ErrorRows.Add(row);
            }

            var existing = _services.Subjects.List()
                .Select(s => s.Name)
                .ToHashSet(StringComparer.OrdinalIgnoreCase);
            foreach (var group in _preview.Rows
                         .Where(r => r.IsValid && !string.IsNullOrWhiteSpace(r.SubjectName))
                         .GroupBy(r => r.SubjectName!.Trim(), StringComparer.OrdinalIgnoreCase)
                         .OrderBy(g => g.Key, StringComparer.OrdinalIgnoreCase))
            {
                DestinationRows.Add(new ImportDestinationRow(group.Key, group.Count(), !existing.Contains(group.Key)));
            }
        }

        StatusMessage = _preview is null
            ? "Choose a .csv or .xlsx file exported from the template."
            : $"{TotalRows} rows · {ValidCount} valid · {ErrorCount} errors";

        OnPropertyChanged(nameof(HasPreview));
        OnPropertyChanged(nameof(HasDestinations));
        OnPropertyChanged(nameof(ShowReview));
        OnPropertyChanged(nameof(TotalRows));
        OnPropertyChanged(nameof(ValidCount));
        OnPropertyChanged(nameof(ErrorCount));
        OnPropertyChanged(nameof(CanImport));
        OnPropertyChanged(nameof(HasErrors));
        OnPropertyChanged(nameof(ImportHelperText));
        ImportCommand.RaiseCanExecuteChanged();
    }

    private void DoImport()
    {
        if (_preview is null || !_preview.CanImport)
        {
            return;
        }

        IsImporting = true;
        Error = null;
        var subjectNames = DestinationRows.Select(d => d.SubjectName).ToList();
        try
        {
            var importer = new Data.Repositories.ImportRepository(_services.Database.Connection);
            var (questionsAdded, subjectsCreated) = importer.Import(_preview);
            var subjectText = subjectNames.Count == 1 ? $" into {subjectNames[0]}" : string.Empty;
            var createdText = subjectsCreated > 0 ? $" ({subjectsCreated} new subjects)" : string.Empty;
            StatusMessage = $"{questionsAdded} questions imported{subjectText}{createdText}.";

            _preview = null;
            PreviewRows.Clear();
            ErrorRows.Clear();
            DestinationRows.Clear();
            FilePath = null;
            FileName = null;
            OnPropertyChanged(nameof(HasPreview));
            OnPropertyChanged(nameof(HasDestinations));
            OnPropertyChanged(nameof(TotalRows));
            OnPropertyChanged(nameof(ValidCount));
            OnPropertyChanged(nameof(ErrorCount));
            OnPropertyChanged(nameof(CanImport));
            OnPropertyChanged(nameof(HasErrors));
            OnPropertyChanged(nameof(ImportHelperText));
            ResultText = StatusMessage;
        }
        catch (Exception ex)
        {
            Error = ex.Message;
        }
        finally
        {
            IsImporting = false;
        }
    }

    private void ClearFile()
    {
        _preview = null;
        FilePath = null;
        FileName = null;
        Error = null;
        ResultText = null;
        RowsFilter = ImportRowsFilter.All;
        PopulatePreview();
        OnPropertyChanged(nameof(HasDestinations));
    }

    private void ShowErrorsOnly() => RowsFilter = ImportRowsFilter.ErrorsOnly;
}
