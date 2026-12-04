namespace MyStudyApp.Core.Models;

public class Subject
{
    public int SubjectId { get; set; }
    public string Name { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}
