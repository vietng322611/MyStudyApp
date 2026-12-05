using MyStudyApp.Core.Models;

namespace MyStudyApp.Core.Study;

/// <summary>
/// Plan item 10 — một lượt học: giữ danh sách câu đã chọn, chốt đáp án và lưu tiến độ ngay.
/// Mỗi câu chỉ được chốt một lần trong lượt.
/// </summary>
public sealed class StudySession
{
    private readonly IReadOnlyList<Question> _questions;
    private readonly IProgressStore _progressStore;
    private readonly HashSet<int> _answered = new();
    private readonly Dictionary<int, AnswerEvaluation> _evaluations = new();
    private readonly Func<DateTime> _clock;

    public StudySession(
        IReadOnlyList<Question> questions,
        IProgressStore progressStore,
        Func<DateTime>? clock = null)
    {
        ArgumentNullException.ThrowIfNull(questions);
        ArgumentNullException.ThrowIfNull(progressStore);

        _questions = questions;
        _progressStore = progressStore;
        _clock = clock ?? (() => DateTime.UtcNow);
    }

    public IReadOnlyList<Question> Questions => _questions;

    public int Total => _questions.Count;

    public int CurrentIndex { get; private set; }

    public bool IsComplete => Total == 0 || _answered.Count == Total;

    public int CorrectCount => _evaluations.Values.Count(e => e.IsCorrect);

    public int IncorrectCount => _evaluations.Count - CorrectCount;

    /// <summary>Tỷ lệ đúng, làm tròn 1 chữ số thập phân. Lượt rỗng = 0.</summary>
    public double AccuracyPercent => Total == 0 ? 0d : Math.Round(CorrectCount / (double)Total * 100d, 1);

    public Question Current => _questions[CurrentIndex];

    public bool IsCurrentAnswered => _answered.Contains(Current.QuestionId);

    public bool TryGetEvaluation(int questionId, out AnswerEvaluation evaluation) => _evaluations.TryGetValue(questionId, out evaluation);

    /// <summary>
    /// Chốt đáp án cho câu hiện tại: chấm, lưu tiến độ ngay, đánh dấu đã trả lời.
    /// Trả về null nếu câu này đã được chốt trước đó trong lượt.
    /// </summary>
    public AnswerEvaluation? Submit(int selectedAnswerOptionId)
    {
        var question = Current;
        if (!_answered.Add(question.QuestionId))
        {
            return null;
        }

        var evaluation = AnswerEvaluator.Evaluate(BuildOptions(question, selectedAnswerOptionId), selectedAnswerOptionId);
        _evaluations[question.QuestionId] = evaluation;
        _progressStore.Save(question.QuestionId, evaluation.Status, _clock());
        return evaluation;
    }

    /// <summary>Tiến tới câu kế tiếp; trả về false khi đã hết lượt.</summary>
    public bool MoveNext()
    {
        if (CurrentIndex >= Total - 1)
        {
            return false;
        }

        CurrentIndex++;
        return true;
    }

    private static IReadOnlyList<AnswerOption> BuildOptions(Question question, int selectedAnswerOptionId)
    {
        if (question.Options.Count != QuestionValidator.RequiredOptionCount)
        {
            throw new InvalidOperationException($"Câu {question.QuestionId} phải có {QuestionValidator.RequiredOptionCount} lựa chọn, hiện có {question.Options.Count}.");
        }

        if (question.Options.All(o => o.AnswerOptionId != selectedAnswerOptionId))
        {
            throw new ArgumentException($"Lựa chọn {selectedAnswerOptionId} không thuộc câu {question.QuestionId}.", nameof(selectedAnswerOptionId));
        }

        return question.Options;
    }
}
