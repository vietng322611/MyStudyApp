namespace MyStudyApp.Core.Models;

public class QuestionProgress
{
    public int QuestionId { get; set; }
    public string Status { get; set; } = string.Empty;
    public DateTime LastAnsweredAt { get; set; }
}
