namespace MyStudyApp.Core.Models;

public class AnswerOption
{
    public int AnswerOptionId { get; set; }
    public int QuestionId { get; set; }
    public string Content { get; set; } = string.Empty;
    public bool IsCorrect { get; set; }
    public int DisplayOrder { get; set; }
}
