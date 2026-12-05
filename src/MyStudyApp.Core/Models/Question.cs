namespace MyStudyApp.Core.Models;

public class Question
{
    public int QuestionId { get; set; }
    public int SubjectId { get; set; }
    public string Content { get; set; } = string.Empty;
    public string? Explanation { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }

    /// <summary>Các lựa chọn A–D, sắp theo DisplayOrder.</summary>
    public List<AnswerOption> Options { get; } = new();
}
