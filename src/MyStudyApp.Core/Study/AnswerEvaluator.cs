using MyStudyApp.Core.Models;

namespace MyStudyApp.Core.Study;

/// <summary>Kết quả chấm một câu trả lời.</summary>
public readonly record struct AnswerEvaluation(int CorrectAnswerOptionId, int SelectedAnswerOptionId, bool IsCorrect)
{
    public QuestionStatus Status => IsCorrect ? QuestionStatus.Correct : QuestionStatus.Incorrect;
}

/// <summary>
/// Plan item 11 — chấm đáp án. Đáp án đúng luôn đọc từ dữ liệu câu hỏi (IsCorrect = true),
/// không bao giờ suy ra từ lựa chọn của người dùng.
/// </summary>
public static class AnswerEvaluator
{
    public static AnswerEvaluation Evaluate(IReadOnlyList<AnswerOption> options, int selectedAnswerOptionId)
    {
        ArgumentNullException.ThrowIfNull(options);

        var correct = options.Where(o => o.IsCorrect).ToList();
        if (correct.Count != 1)
        {
            throw new InvalidOperationException($"Câu hỏi phải có đúng 1 đáp án đúng, hiện có {correct.Count}.");
        }

        var correctOption = correct[0];
        var selectedExists = options.Any(o => o.AnswerOptionId == selectedAnswerOptionId);
        if (!selectedExists)
        {
            throw new ArgumentException($"Lựa chọn {selectedAnswerOptionId} không thuộc câu hỏi này.", nameof(selectedAnswerOptionId));
        }

        return new AnswerEvaluation(
            correctOption.AnswerOptionId,
            selectedAnswerOptionId,
            correctOption.AnswerOptionId == selectedAnswerOptionId);
    }
}
