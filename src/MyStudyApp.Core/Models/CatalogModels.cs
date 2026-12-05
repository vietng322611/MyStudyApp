namespace MyStudyApp.Core.Models;

/// <summary>Một dòng trong bảng Subjects: tên môn + thống kê tiến độ.</summary>
public sealed class SubjectStats
{
    public int SubjectId { get; init; }

    public string Name { get; init; } = string.Empty;

    public int CorrectCount { get; init; }

    public int IncorrectCount { get; init; }

    public int TotalQuestions { get; init; }

    public bool HasQuestions => TotalQuestions > 0;

    /// <summary>Tỷ lệ đúng trên tổng số câu của môn, làm tròn 1 chữ số thập phân.</summary>
    public double AccuracyPercent => TotalQuestions == 0
        ? 0d
        : Math.Round(CorrectCount / (double)TotalQuestions * 100d, 1);

    public string AccuracyText => $"{AccuracyPercent:0.#}%";

    public string CountText => TotalQuestions == 1 ? "1 question" : $"{TotalQuestions} questions";
}

/// <summary>Một dòng trong danh sách Questions (2 dòng: nội dung + trạng thái/môn).</summary>
public sealed class QuestionListItem
{
    public int QuestionId { get; init; }

    public int SubjectId { get; init; }

    public string SubjectName { get; init; } = string.Empty;

    public string Content { get; init; } = string.Empty;

    public string StatusText { get; init; } = string.Empty;

    /// <summary>Nhãn của lựa chọn đúng (A–D).</summary>
    public string CorrectLetter { get; init; } = string.Empty;

    /// <summary>Nội dung lựa chọn đúng, dùng cho dòng phụ của danh sách.</summary>
    public string CorrectOptionText { get; init; } = string.Empty;

    public bool IsCorrect { get; init; }

    public bool IsIncorrect { get; init; }

    public bool IsUnanswered => !IsCorrect && !IsIncorrect;

    public bool HasStatusBadge => IsCorrect || IsIncorrect;

    /// <summary>Dòng phụ: "Correct: B · Pancreas" (tối đa 60 ký tự của lựa chọn).</summary>
    public string CorrectSummary
    {
        get
        {
            if (string.IsNullOrEmpty(CorrectLetter))
            {
                return "No correct answer";
            }

            var preview = CorrectOptionText.Length <= 60
                ? CorrectOptionText
                : CorrectOptionText[..57].TrimEnd() + "...";
            return $"Correct: {CorrectLetter} · {preview}";
        }
    }
}
