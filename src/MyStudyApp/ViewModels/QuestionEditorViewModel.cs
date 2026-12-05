using System.Collections.ObjectModel;
using MyStudyApp.Core.Models;
using MyStudyApp.Core.Study;
using MyStudyApp.Services;

namespace MyStudyApp.ViewModels;

/// <summary>Màn Question Editor: tạo/sửa câu hỏi với validate inline.</summary>
public sealed class QuestionEditorViewModel : ViewModelBase
{
    private readonly AppServices _services;
    private readonly MainWindowViewModel _shell;
    private readonly int? _questionId;
    private readonly int _originalCorrectIndex;

    private int _subjectId;
    private string _content = string.Empty;
    private string? _explanation;
    private int _correctIndex;
    private string? _generalError;
    private bool _isSaving;

    public QuestionEditorViewModel(AppServices services, MainWindowViewModel shell, int? questionId, int? defaultSubjectId)
    {
        _services = services;
        _shell = shell;
        _questionId = questionId;

        var subjects = services.Subjects.List();
        foreach (var subject in subjects)
        {
            Subjects.Add(subject);
        }

        OptionRows.Add(new OptionEditorRow(this, 0, "A"));
        OptionRows.Add(new OptionEditorRow(this, 1, "B"));
        OptionRows.Add(new OptionEditorRow(this, 2, "C"));
        OptionRows.Add(new OptionEditorRow(this, 3, "D"));

        if (questionId is not null)
        {
            Load(questionId.Value);
        }
        else
        {
            _subjectId = defaultSubjectId ?? subjects.FirstOrDefault()?.SubjectId ?? 0;
        }

        _originalCorrectIndex = _correctIndex;

        SaveCommand = new RelayCommand(Save, () => !IsSaving && _subjectId > 0);
        CancelCommand = new RelayCommand(Cancel);
        SetCorrectCommand = new RelayCommand<string>(index => SetCorrect(index));
    }

    public ObservableCollection<Subject> Subjects { get; } = new();

    public ObservableCollection<OptionEditorRow> OptionRows { get; } = new();

    public bool IsNew => _questionId is null;

    public string Title => IsNew ? "New question" : "Edit question";

    public string Breadcrumb => Subjects.FirstOrDefault(s => s.SubjectId == _subjectId)?.Name is { } name
        ? $"Questions / {name} / {(IsNew ? "New" : "Edit")}"
        : "Questions / New";

    public int SubjectId
    {
        get => _subjectId;
        set
        {
            if (SetProperty(ref _subjectId, value))
            {
                OnPropertyChanged(nameof(Breadcrumb));
                SaveCommand.RaiseCanExecuteChanged();
            }
        }
    }

    public string Content
    {
        get => _content;
        set
        {
            if (SetProperty(ref _content, value))
            {
                OnPropertyChanged(nameof(ContentCounter));
                ContentError = null;
            }
        }
    }

    public string ContentCounter => $"{Content.Length}/{QuestionValidator.MaxContentLength}";

    public bool ContentTooLong => Content.Length > QuestionValidator.MaxContentLength;

    public string? Explanation
    {
        get => _explanation;
        set
        {
            if (SetProperty(ref _explanation, value))
            {
                OnPropertyChanged(nameof(ExplanationCounter));
                ExplanationError = null;
            }
        }
    }

    public string ExplanationCounter => $"{(Explanation ?? string.Empty).Length}/{QuestionValidator.MaxExplanationLength}";

    public string? ContentError { get; private set; }

    public string? ExplanationError { get; private set; }

    public string? OptionsError { get; private set; }

    public string? CorrectOptionError { get; private set; }

    public string? GeneralError
    {
        get => _generalError;
        private set => SetProperty(ref _generalError, value);
    }

    public bool IsSaving
    {
        get => _isSaving;
        private set
        {
            if (SetProperty(ref _isSaving, value))
            {
                SaveCommand.RaiseCanExecuteChanged();
            }
        }
    }

    /// <summary>Đổi đáp án đúng sẽ reset tiến độ câu — hiện note cho người dùng.</summary>
    public bool ShowProgressResetNote => !IsNew && _correctIndex != _originalCorrectIndex;

    public RelayCommand SaveCommand { get; }

    public RelayCommand CancelCommand { get; }

    public RelayCommand<string> SetCorrectCommand { get; }

    public void SelectCorrect(int index)
    {
        SetCorrect(index.ToString());
    }

    private void SetCorrect(string? indexText)
    {
        if (!int.TryParse(indexText, out var index) || index < 0 || index >= QuestionValidator.RequiredOptionCount)
        {
            return;
        }

        _correctIndex = index;
        foreach (var row in OptionRows)
        {
            row.IsCorrect = row.Index == index;
        }

        CorrectOptionError = null;
        OnPropertyChanged(nameof(ShowProgressResetNote));
    }

    private void Load(int questionId)
    {
        var question = _services.Catalog.GetQuestion(questionId);
        if (question is null)
        {
            GeneralError = "This question no longer exists.";
            return;
        }

        _subjectId = question.SubjectId;
        _content = question.Content;
        _explanation = question.Explanation;
        for (var i = 0; i < question.Options.Count && i < OptionRows.Count; i++)
        {
            OptionRows[i].Content = question.Options[i].Content;
            if (question.Options[i].IsCorrect)
            {
                _correctIndex = i;
                OptionRows[i].IsCorrect = true;
            }
        }

        OnPropertyChanged(nameof(Content));
        OnPropertyChanged(nameof(Explanation));
        OnPropertyChanged(nameof(ContentCounter));
        OnPropertyChanged(nameof(ExplanationCounter));
        OnPropertyChanged(nameof(Breadcrumb));
    }

    private void Save()
    {
        ClearErrors();

        var options = OptionRows.Select(r => r.Content).ToList();
        var result = QuestionValidator.ValidateQuestion(Content, Explanation, options, _correctIndex);
        if (!result.IsValid)
        {
            MapErrors(result);
            return;
        }

        if (_subjectId <= 0)
        {
            GeneralError = "Select a subject.";
            return;
        }

        IsSaving = true;
        try
        {
            var trimmedExplanation = string.IsNullOrWhiteSpace(Explanation) ? null : Explanation!.Trim();
            var trimmedOptions = options.Select(o => o.Trim()).ToArray();

            if (_questionId is null)
            {
                _services.Questions.Add(_subjectId, Content.Trim(), trimmedExplanation, _correctIndex, trimmedOptions);
            }
            else
            {
                _services.Questions.Update(_questionId.Value, Content.Trim(), trimmedExplanation, _correctIndex, trimmedOptions);
            }

            _shell.ReturnToQuestions(_subjectId);
        }
        catch (Exception ex)
        {
            GeneralError = ex.Message;
        }
        finally
        {
            IsSaving = false;
        }
    }

    private void ClearErrors()
    {
        ContentError = null;
        ExplanationError = null;
        OptionsError = null;
        CorrectOptionError = null;
        GeneralError = null;
        foreach (var row in OptionRows)
        {
            row.Error = null;
        }

        NotifyErrors();
    }

    private void MapErrors(Core.Validation.ValidationResult result)
    {
        ContentError = result.FirstMessage(QuestionValidator.FieldContent);
        ExplanationError = result.FirstMessage(QuestionValidator.FieldExplanation);
        OptionsError = result.FirstMessage(QuestionValidator.FieldOptions);
        CorrectOptionError = result.FirstMessage(QuestionValidator.FieldCorrectOption);

        for (var i = 0; i < OptionRows.Count; i++)
        {
            OptionRows[i].Error = result.FirstMessage(QuestionValidator.OptionField(i));
        }

        NotifyErrors();
    }

    private void NotifyErrors()
    {
        OnPropertyChanged(nameof(ContentError));
        OnPropertyChanged(nameof(ExplanationError));
        OnPropertyChanged(nameof(OptionsError));
        OnPropertyChanged(nameof(CorrectOptionError));
    }

    private void Cancel() => _shell.ReturnToQuestions(_subjectId > 0 ? _subjectId : null);
}

/// <summary>Một dòng option A–D trong editor.</summary>
public sealed class OptionEditorRow : ViewModelBase
{
    private readonly QuestionEditorViewModel _owner;
    private string _content = string.Empty;
    private bool _isCorrect;
    private string? _error;

    public OptionEditorRow(QuestionEditorViewModel owner, int index, string letter)
    {
        _owner = owner;
        Index = index;
        Letter = letter;
    }

    public int Index { get; }

    public string Letter { get; }

    public string Content
    {
        get => _content;
        set
        {
            if (SetProperty(ref _content, value))
            {
                OnPropertyChanged(nameof(Counter));
                Error = null;
            }
        }
    }

    public string Counter => $"{Content.Length}/{QuestionValidator.MaxOptionLength}";

    public bool IsCorrect
    {
        get => _isCorrect;
        set => SetProperty(ref _isCorrect, value);
    }

    public string? Error
    {
        get => _error;
        set => SetProperty(ref _error, value);
    }

    /// <summary>Chọn radio → đặt đáp án đúng cho câu.</summary>
    public void SelectAsCorrect() => _owner.SelectCorrect(Index);
}
