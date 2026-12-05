using System.Collections.ObjectModel;
using MyStudyApp.Core.Models;
using MyStudyApp.Core.Study;
using MyStudyApp.Services;

namespace MyStudyApp.ViewModels;

/// <summary>Màn Study: setup số câu + chế độ, rồi chạy từng câu, rồi summary.</summary>
public sealed class StudyViewModel : ViewModelBase
{
    private readonly AppServices _services;
    private readonly int _subjectId;

    private StudyStage _stage = StudyStage.Setup;
    private int _questionCount = 30;
    private int _availableCount;
    private bool _reviewPriority = true;
    private string? _error;
    private StudySession? _session;

    private int _displayIndex;
    private int? _selectedOptionId;
    private AnswerEvaluation? _evaluation;
    private bool _isSubmitted;

    public StudyViewModel(AppServices services, MainWindowViewModel shell, int subjectId, string subjectName)
    {
        _services = services;
        Shell = shell;
        _subjectId = subjectId;
        SubjectName = subjectName;

        var candidates = _services.Catalog.GetCandidates(subjectId);
        _availableCount = candidates.Count;
        _questionCount = Math.Clamp(_availableCount == 0 ? 1 : Math.Min(30, _availableCount), 1, 1000);

        StartCommand = new RelayCommand(StartSession, () => AvailableCount > 0 && QuestionCount >= 1 && QuestionCount <= 1000);
        IncrementCountCommand = new RelayCommand(() => QuestionCount++);
        DecrementCountCommand = new RelayCommand(() => QuestionCount--);
        CheckCommand = new RelayCommand(CheckAnswer, () => !IsSubmitted && SelectedOptionId is not null);
        NextCommand = new RelayCommand(Next, () => IsSubmitted);
        QuitCommand = new RelayCommand(() => Shell.ReturnToSubjects());
        SelectOptionCommand = new RelayCommand<string>(letter => SelectByLetter(letter));
        ReviewAnswersCommand = new RelayCommand(() => Shell.ShowReview(_session!, SubjectName));
        BackToSubjectsCommand = new RelayCommand(() => Shell.ReturnToSubjects());
        RetrySetupCommand = new RelayCommand(() => Stage = StudyStage.Setup);
        SetModeCommand = new RelayCommand<string>(SetMode);
    }

    public MainWindowViewModel Shell { get; }

    public string SubjectName { get; }

    /// <summary>Tiêu đề dialog setup: "Study Biology".</summary>
    public string StudyTitle => $"Study {SubjectName}";

    public StudyStage Stage
    {
        get => _stage;
        private set
        {
            if (SetProperty(ref _stage, value))
            {
                OnPropertyChanged(nameof(IsSetup));
                OnPropertyChanged(nameof(IsQuestion));
                OnPropertyChanged(nameof(IsSummary));

                // Top bar của shell phụ thuộc vào stage (Setup cần chrome phía sau
                // scrim, Question/Summary thì không), nên phải báo cho shell biết.
                Shell.RefreshShellBar();
            }
        }
    }

    public bool IsSetup => Stage == StudyStage.Setup;

    public bool IsQuestion => Stage == StudyStage.Question;

    public bool IsSummary => Stage == StudyStage.Summary;

    // ---------- Setup ----------
    public int AvailableCount => _availableCount;

    public bool HasQuestions => _availableCount > 0;

    public bool HasNoQuestions => _availableCount == 0;

    public int QuestionCount
    {
        get => _questionCount;
        set
        {
            var clamped = Math.Clamp(value, 1, 1000);
            if (SetProperty(ref _questionCount, clamped))
            {
                OnPropertyChanged(nameof(QuestionCountHint));
                StartCommand.RaiseCanExecuteChanged();
            }
        }
    }

    public string QuestionCountHint => QuestionCount > AvailableCount
        ? $"Only {AvailableCount} questions available. This session will use all {AvailableCount}."
        : $"{QuestionCount} of {AvailableCount} available";

    public bool ReviewPriority
    {
        get => _reviewPriority;
        set
        {
            if (SetProperty(ref _reviewPriority, value))
            {
                OnPropertyChanged(nameof(IsRandom));
                OnPropertyChanged(nameof(OrderDescription));
            }
        }
    }

    public bool IsRandom
    {
        get => !_reviewPriority;
        set => ReviewPriority = !value;
    }

    /// <summary>Diễn giải chỉ hiện cho lựa chọn đang chọn, tránh hai khối text cạnh nhau.</summary>
    public string OrderDescription => _reviewPriority
        ? "Picks unanswered and incorrect questions first, then fills with correct ones."
        : "Picks questions from the whole subject without weighting by past results.";

    public string? Error
    {
        get => _error;
        private set
        {
            if (SetProperty(ref _error, value))
            {
                OnPropertyChanged(nameof(HasAnswersError));
            }
        }
    }

    public bool HasAnswersError => !string.IsNullOrWhiteSpace(Error);

    // ---------- Question ----------
    public ObservableCollection<OptionRowViewModel> Options { get; } = new();

    public string QuestionText => _session is null ? string.Empty : _session.Current.Content;

    public string? Explanation => _session is null || _isSubmitted == false ? null : EmptyToNull(_session.Current.Explanation);

    public bool HasExplanation => !string.IsNullOrWhiteSpace(Explanation);

    public string ProgressText => _session is null ? "0 / 0" : $"{_displayIndex + 1} / {_session.Total}";

    public double ProgressFraction => _session is null || _session.Total == 0 ? 0d : (_displayIndex + 1) / (double)_session.Total;

    public int? SelectedOptionId
    {
        get => _selectedOptionId;
        private set
        {
            if (SetProperty(ref _selectedOptionId, value))
            {
                CheckCommand.RaiseCanExecuteChanged();
                OnPropertyChanged(nameof(ShowSelectHelper));
                RefreshOptionStates();
            }
        }
    }

    public bool IsSubmitted
    {
        get => _isSubmitted;
        private set
        {
            if (SetProperty(ref _isSubmitted, value))
            {
                OnPropertyChanged(nameof(IsNotSubmitted));
                OnPropertyChanged(nameof(ShowSelectHelper));
                OnPropertyChanged(nameof(Explanation));
                OnPropertyChanged(nameof(HasExplanation));
                OnPropertyChanged(nameof(IsLastQuestion));
                OnPropertyChanged(nameof(NextButtonText));
                CheckCommand.RaiseCanExecuteChanged();
                NextCommand.RaiseCanExecuteChanged();
                RefreshOptionStates();
            }
        }
    }

    public bool IsNotSubmitted => !IsSubmitted;

    /// <summary>Helper bên trái action bar khi chưa chọn đáp án.</summary>
    public bool ShowSelectHelper => !IsSubmitted && SelectedOptionId is null;

    public bool IsLastQuestion => _session is not null && _displayIndex >= _session.Total - 1;

    public string NextButtonText => IsLastQuestion ? "See summary" : "Next";

    public string? AnswerFeedback => _evaluation is null ? null : _evaluation.Value.IsCorrect ? "Correct" : "Incorrect";

    public bool ShowCorrectFeedback => _isSubmitted && _evaluation is { IsCorrect: true };

    public bool ShowIncorrectFeedback => _isSubmitted && _evaluation is { IsCorrect: false };

    // ---------- Summary ----------
    public string SummaryPercent => _session is null ? "0%" : $"{_session.AccuracyPercent:0.#}%";

    public int SummaryCorrect => _session?.CorrectCount ?? 0;

    public int SummaryIncorrect => _session?.IncorrectCount ?? 0;

    public int SummaryTotal => _session?.Total ?? 0;

    public bool SummaryAllCorrect => SummaryIncorrect == 0 && SummaryTotal > 0;

    public RelayCommand StartCommand { get; }

    public RelayCommand IncrementCountCommand { get; }

    public RelayCommand DecrementCountCommand { get; }

    public RelayCommand CheckCommand { get; }

    public RelayCommand NextCommand { get; }

    public RelayCommand QuitCommand { get; }

    public RelayCommand<string> SelectOptionCommand { get; }

    public RelayCommand<string> SetModeCommand { get; }

    public RelayCommand ReviewAnswersCommand { get; }

    public RelayCommand BackToSubjectsCommand { get; }

    public RelayCommand RetrySetupCommand { get; }

    private void StartSession()
    {
        try
        {
            Error = null;
            var candidates = _services.Catalog.GetCandidates(_subjectId);
            var mode = ReviewPriority ? StudyMode.ReviewPriority : StudyMode.Random;
            var ids = QuizSelector.Select(mode, candidates, QuestionCount);
            if (ids.Count == 0)
            {
                Error = "No questions available for this subject.";
                return;
            }

            var questions = _services.Catalog.GetQuestions(ids);
            _session = new StudySession(questions, _services.Progress);
            _displayIndex = 0;
            _selectedOptionId = null;
            _evaluation = null;
            _isSubmitted = false;
            LoadCurrentQuestion();
            Stage = StudyStage.Question;
        }
        catch (Exception ex)
        {
            Error = ex.Message;
        }
    }

    private void LoadCurrentQuestion()
    {
        Options.Clear();
        if (_session is null)
        {
            return;
        }

        var question = _session.Current;
        for (var i = 0; i < question.Options.Count; i++)
        {
            var option = question.Options[i];
            Options.Add(new OptionRowViewModel(option.AnswerOptionId, QuestionValidator.OptionLetter(i), option.Content));
        }

        OnPropertyChanged(nameof(QuestionText));
        OnPropertyChanged(nameof(ProgressText));
        OnPropertyChanged(nameof(ProgressFraction));
        OnPropertyChanged(nameof(IsLastQuestion));
        OnPropertyChanged(nameof(NextButtonText));
        OnPropertyChanged(nameof(Explanation));
        OnPropertyChanged(nameof(HasExplanation));
        OnPropertyChanged(nameof(AnswerFeedback));
        RefreshOptionStates();
    }

    private void SelectByLetter(string? letter)
    {
        if (IsSubmitted || string.IsNullOrWhiteSpace(letter))
        {
            return;
        }

        var row = Options.FirstOrDefault(o => string.Equals(o.Letter, letter.Trim(), StringComparison.OrdinalIgnoreCase));
        if (row is not null)
        {
            SelectedOptionId = row.AnswerOptionId;
        }
    }

    private void SetMode(string? mode) => ReviewPriority = !string.Equals(mode, "random", StringComparison.OrdinalIgnoreCase);

    private void CheckAnswer()
    {
        if (_session is null || SelectedOptionId is null || IsSubmitted)
        {
            return;
        }

        var evaluation = _session.Submit(SelectedOptionId.Value);
        if (evaluation is null)
        {
            return;
        }

        _evaluation = evaluation;
        IsSubmitted = true;
        OnPropertyChanged(nameof(AnswerFeedback));
        OnPropertyChanged(nameof(ShowCorrectFeedback));
        OnPropertyChanged(nameof(ShowIncorrectFeedback));
    }

    private void Next()
    {
        if (_session is null || !IsSubmitted)
        {
            return;
        }

        if (_session.IsComplete)
        {
            RaiseSummaryChanged();
            Stage = StudyStage.Summary;
            return;
        }

        if (_session.MoveNext())
        {
            _displayIndex = _session.CurrentIndex;
            _selectedOptionId = null;
            _evaluation = null;
            _isSubmitted = false;
            OnPropertyChanged(nameof(SelectedOptionId));
            OnPropertyChanged(nameof(IsSubmitted));
            OnPropertyChanged(nameof(IsNotSubmitted));
            OnPropertyChanged(nameof(ShowSelectHelper));
            OnPropertyChanged(nameof(AnswerFeedback));
            OnPropertyChanged(nameof(ShowCorrectFeedback));
            OnPropertyChanged(nameof(ShowIncorrectFeedback));
            LoadCurrentQuestion();
        }
    }

    private void RaiseSummaryChanged()
    {
        OnPropertyChanged(nameof(SummaryPercent));
        OnPropertyChanged(nameof(SummaryCorrect));
        OnPropertyChanged(nameof(SummaryIncorrect));
        OnPropertyChanged(nameof(SummaryTotal));
        OnPropertyChanged(nameof(SummaryAllCorrect));
    }

    private void RefreshOptionStates()
    {
        if (_session is null)
        {
            return;
        }

        var correctId = _session.Current.Options.FirstOrDefault(o => o.IsCorrect)?.AnswerOptionId;
        foreach (var row in Options)
        {
            row.IsSelected = row.AnswerOptionId == SelectedOptionId;
            row.ShowAsCorrect = IsSubmitted && row.AnswerOptionId == correctId;
            row.ShowAsIncorrect = IsSubmitted && row.AnswerOptionId == SelectedOptionId && row.AnswerOptionId != correctId;
            row.ShowCorrectLabel = row.ShowAsCorrect;
            row.ShowYourAnswerLabel = row.ShowAsIncorrect;
        }
    }

    private static string? EmptyToNull(string? value) => string.IsNullOrWhiteSpace(value) ? null : value;
}

public enum StudyStage
{
    Setup,
    Question,
    Summary
}

/// <summary>Một lựa chọn A–D trong màn Study.</summary>
public sealed class OptionRowViewModel : ViewModelBase
{
    private bool _isSelected;
    private bool _showAsCorrect;
    private bool _showAsIncorrect;

    public OptionRowViewModel(int answerOptionId, string letter, string content)
    {
        AnswerOptionId = answerOptionId;
        Letter = letter;
        Content = content;
    }

    public int AnswerOptionId { get; }

    public string Letter { get; }

    public string Content { get; }

    public bool IsSelected
    {
        get => _isSelected;
        set
        {
            if (SetProperty(ref _isSelected, value))
            {
                OnPropertyChanged(nameof(IsInteractive));
            }
        }
    }

    public bool ShowAsCorrect
    {
        get => _showAsCorrect;
        set => SetProperty(ref _showAsCorrect, value);
    }

    public bool ShowAsIncorrect
    {
        get => _showAsIncorrect;
        set => SetProperty(ref _showAsIncorrect, value);
    }

    public bool IsInteractive => !ShowAsCorrect && !ShowAsIncorrect;

    public bool ShowCorrectLabel { get; set; }

    public bool ShowYourAnswerLabel { get; set; }
}
