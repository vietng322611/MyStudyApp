namespace MyStudyApp.ViewModels;

/// <summary>Một dòng ở bước Destination: môn đích + số câu + sẽ tạo mới hay dùng lại.</summary>
public sealed class ImportDestinationRow
{
    public ImportDestinationRow(string subjectName, int questionCount, bool isNew)
    {
        SubjectName = subjectName;
        QuestionCount = questionCount;
        IsNew = isNew;
    }

    public string SubjectName { get; }

    public int QuestionCount { get; }

    public bool IsNew { get; }

    public string ActionText => IsNew ? "New subject" : "Existing subject";

    public string CountText => QuestionCount == 1 ? "1 question" : $"{QuestionCount} questions";
}
