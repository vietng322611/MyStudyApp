using System.Collections.ObjectModel;
using MyStudyApp.Core.Study;

namespace MyStudyApp.ViewModels;

/// <summary>Màn Review Answers: danh sách câu + chi tiết, có filter.</summary>
public sealed class ReviewViewModel : ViewModelBase
{
    private readonly StudySession _session;
    private readonly List<ReviewItemViewModel> _all = new();

    private ReviewFilter _filter = ReviewFilter.All;
    private ReviewItemViewModel? _selected;

    public ReviewViewModel(MainWindowViewModel shell, StudySession session, string subjectName)
    {
        Shell = shell;
        _session = session;
        SubjectName = subjectName;

        foreach (var question in session.Questions)
        {
            session.TryGetEvaluation(question.QuestionId, out var evaluation);
            _all.Add(new ReviewItemViewModel(_all.Count + 1, question, evaluation));
        }

        BackCommand = new RelayCommand(() => Shell.ReturnToSummary());
        SetFilterCommand = new RelayCommand<string>(SetFilter);
        MoveCommand = new RelayCommand<string>(Move);

        ApplyFilter(ReviewFilter.All);
    }

    public MainWindowViewModel Shell { get; }

    public string SubjectName { get; }

    public ObservableCollection<ReviewItemViewModel> Items { get; } = new();

    public ReviewItemViewModel? Selected
    {
        get => _selected;
        set
        {
            if (SetProperty(ref _selected, value))
            {
                OnPropertyChanged(nameof(Details));
                OnPropertyChanged(nameof(HasSelection));
            }
        }
    }

    public ReviewItemViewModel? Details => Selected;

    public bool HasSelection => Selected is not null;

    public bool IsAllFilter => _filter == ReviewFilter.All;

    public bool IsIncorrectFilter => _filter == ReviewFilter.IncorrectOnly;

    public bool IsCorrectFilter => _filter == ReviewFilter.CorrectOnly;

    public string Header => $"{SubjectName} · {_session.CorrectCount}/{_session.Total} correct";

    /// <summary>Thông báo khi filter không còn dòng nào.</summary>
    public string EmptyFilterMessage => _filter switch
    {
        ReviewFilter.IncorrectOnly => "No incorrect answers in this session.",
        ReviewFilter.CorrectOnly => "No correct answers in this session.",
        _ => "No questions in this session."
    };

    public bool IsEmpty => Items.Count == 0;

    public RelayCommand BackCommand { get; }

    public RelayCommand<string> SetFilterCommand { get; }

    public RelayCommand<string> MoveCommand { get; }

    private void SetFilter(string? filter)
    {
        var parsed = filter switch
        {
            "incorrect" => ReviewFilter.IncorrectOnly,
            "correct" => ReviewFilter.CorrectOnly,
            _ => ReviewFilter.All
        };
        ApplyFilter(parsed);
    }

    private void ApplyFilter(ReviewFilter filter)
    {
        _filter = filter;
        Items.Clear();
        foreach (var item in _all.Where(Matches))
        {
            Items.Add(item);
        }

        Selected = Items.FirstOrDefault();
        OnPropertyChanged(nameof(IsAllFilter));
        OnPropertyChanged(nameof(IsIncorrectFilter));
        OnPropertyChanged(nameof(IsCorrectFilter));
        OnPropertyChanged(nameof(IsEmpty));
        OnPropertyChanged(nameof(EmptyFilterMessage));
    }

    private bool Matches(ReviewItemViewModel item) => _filter switch
    {
        ReviewFilter.IncorrectOnly => !item.IsCorrect,
        ReviewFilter.CorrectOnly => item.IsCorrect,
        _ => true
    };

    private void Move(string? direction)
    {
        if (Items.Count == 0)
        {
            return;
        }

        var index = Selected is null ? 0 : Items.IndexOf(Selected);
        var next = direction switch
        {
            "up" => Math.Max(0, index - 1),
            "down" => Math.Min(Items.Count - 1, index + 1),
            "1" => 0,
            _ => index
        };
        Selected = Items[next];
    }
}

public enum ReviewFilter
{
    All,
    IncorrectOnly,
    CorrectOnly
}

/// <summary>Một câu trong danh sách Review.</summary>
public sealed class ReviewItemViewModel
{
    public ReviewItemViewModel(int index, Core.Models.Question question, AnswerEvaluation evaluation)
    {
        Index = index;
        QuestionId = question.QuestionId;
        Content = question.Content;
        Explanation = question.Explanation;
        IsCorrect = evaluation.IsCorrect;

        var correctId = question.Options.FirstOrDefault(o => o.IsCorrect)?.AnswerOptionId;
        var selectedId = evaluation.SelectedAnswerOptionId;

        for (var i = 0; i < question.Options.Count; i++)
        {
            var option = question.Options[i];
            Options.Add(new ReviewOptionViewModel(
                QuestionValidator.OptionLetter(i),
                option.Content,
                option.AnswerOptionId == correctId,
                option.AnswerOptionId == selectedId));
        }

        CorrectAnswerText = string.Join(" ", Options.Where(o => o.IsCorrect).Select(o => $"{o.Letter}. {o.Content}"));
        YourAnswerText = string.Join(" ", Options.Where(o => o.IsSelected).Select(o => $"{o.Letter}. {o.Content}"));
    }

    public int QuestionId { get; }

    /// <summary>Số thứ tự 1-based trong lượt học, hiển thị 2 chữ số.</summary>
    public int Index { get; }

    public string IndexText => Index.ToString("00");

    public string Content { get; }

    public string? Explanation { get; }

    public bool HasExplanation => !string.IsNullOrWhiteSpace(Explanation);

    public bool IsCorrect { get; }

    public bool IsIncorrect => !IsCorrect;

    public string StatusText => IsCorrect ? "Correct" : "Incorrect";

    public string CorrectAnswerText { get; }

    public string YourAnswerText { get; }

    /// <summary>Trạng thái tích lũy hiện tại của câu, đặt ở footer detail.</summary>
    public string CurrentStatusText => IsCorrect ? "Current status: Correct" : "Current status: Incorrect";

    public List<ReviewOptionViewModel> Options { get; } = new();
}

public sealed class ReviewOptionViewModel
{
    public ReviewOptionViewModel(string letter, string content, bool isCorrect, bool isSelected)
    {
        Letter = letter;
        Content = content;
        IsCorrect = isCorrect;
        IsSelected = isSelected;
    }

    public string Letter { get; }

    public string Content { get; }

    public bool IsCorrect { get; }

    public bool IsSelected { get; }

    public bool ShowCorrectLabel => IsCorrect;

    public bool ShowYourAnswerLabel => IsSelected && !IsCorrect;
}
