namespace MyStudyApp.Core.Study;

/// <summary>
/// Trạng thái học của một câu hỏi. Unanswered = không có bản ghi QuestionProgress.
/// </summary>
public enum QuestionStatus
{
    Unanswered = 0,
    Correct = 1,
    Incorrect = 2
}

public static class QuestionStatusExtensions
{
    public const string CorrectText = "Correct";
    public const string IncorrectText = "Incorrect";

    /// <summary>Chuyển sang chuỗi lưu trong DB. Unanswered không có giá trị lưu.</summary>
    public static string ToStorageValue(this QuestionStatus status) => status switch
    {
        QuestionStatus.Correct => CorrectText,
        QuestionStatus.Incorrect => IncorrectText,
        _ => throw new ArgumentOutOfRangeException(nameof(status), status, "Unanswered không được lưu vào QuestionProgress.")
    };

    /// <summary>Đọc từ DB: null/rỗng = Unanswered, khớp không phân biệt hoa thường.</summary>
    public static QuestionStatus FromStorageValue(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return QuestionStatus.Unanswered;
        }

        if (string.Equals(value.Trim(), CorrectText, StringComparison.OrdinalIgnoreCase))
        {
            return QuestionStatus.Correct;
        }

        if (string.Equals(value.Trim(), IncorrectText, StringComparison.OrdinalIgnoreCase))
        {
            return QuestionStatus.Incorrect;
        }

        throw new ArgumentException($"Trạng thái không hợp lệ: '{value}'.", nameof(value));
    }
}
