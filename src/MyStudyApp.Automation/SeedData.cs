using MyStudyApp.Core.Models;
using MyStudyApp.Services;

namespace MyStudyApp.Automation;

/// <summary>
/// Dữ liệu mẫu cho test E2E và cửa sổ dev, tạo thẳng qua repository (không qua UI)
/// để mỗi scene có sẵn nội dung ổn định.
/// </summary>
public static class SeedData
{
    /// <summary>Một môn 4 câu, đủ để chạy hết một lượt Study ngắn.</summary>
    public static (int SubjectId, string SubjectName) CreateBiology(AppServices services)
    {
        var subjectId = services.Subjects.Add("Biology");
        for (var i = 1; i <= 4; i++)
        {
            services.Questions.Add(
                subjectId,
                $"Biology question {i}?",
                $"Explanation for biology question {i}.",
                i % 4,
                $"Option {i}A",
                $"Option {i}B",
                $"Option {i}C",
                $"Option {i}D");
        }

        return (subjectId, "Biology");
    }

    /// <summary>Môn rỗng, để test empty state "This subject has no questions yet".</summary>
    public static (int SubjectId, string SubjectName) CreateEmptySubject(AppServices services, string name = "Empty")
    {
        var subjectId = services.Subjects.Add(name);
        return (subjectId, name);
    }

    /// <summary>Hai môn có dữ liệu, để test combo chuyển môn ở màn Questions.</summary>
    public static (int BiologyId, int ChemistryId) CreateTwoSubjects(AppServices services)
    {
        var biology = services.Subjects.Add("Biology");
        var chemistry = services.Subjects.Add("Chemistry");

        services.Questions.Add(chemistry, "What is the atomic number of carbon?", "Six.", 2, "5", "6", "7", "8");
        services.Questions.Add(chemistry, "What is H2O?", "Water.", 1, "Salt", "Water", "Acid", "Gas");

        return (biology, chemistry);
    }

    /// <summary>Đánh dấu tiến độ để màn Subjects có số liệu và danh sách câu có badge trạng thái.</summary>
    public static void MarkProgress(AppServices services, int subjectId, int correct, int incorrect)
    {
        var questions = services.Catalog.GetCandidates(subjectId);
        for (var i = 0; i < questions.Count && i < correct + incorrect; i++)
        {
            var status = i < correct ? Core.Study.QuestionStatus.Correct : Core.Study.QuestionStatus.Incorrect;
            services.Progress.Save(questions[i].QuestionId, status, DateTime.UtcNow);
        }
    }

    /// <summary>Đọc một Subject từ DB (dùng cho assert).</summary>
    public static Subject? GetSubject(AppServices services, int subjectId) => services.Subjects.Get(subjectId);
}
