using MyStudyApp.Automation;
using MyStudyApp.Core.Models;
using MyStudyApp.Core.Study;
using MyStudyApp.Services;
using Xunit;

namespace MyStudyApp.Automation.Tests;

/// <summary>
/// Kiểm tra phần lớn logic của driver (không cần Avalonia): seed dữ liệu, truy vấn trạng thái,
/// và luồng nghiệp vụ mà E2E sẽ dựa vào.
/// </summary>
public sealed class SeedDataTests
{
    [Fact]
    public void CreateBiology_seeds_one_subject_with_four_questions()
    {
        using var services = TestServices.Create();
        var (subjectId, name) = SeedData.CreateBiology(services);

        Assert.Equal("Biology", name);
        Assert.Equal(4, services.Catalog.GetCandidates(subjectId).Count);
        Assert.Equal("Biology", SeedData.GetSubject(services, subjectId)!.Name);
    }

    [Fact]
    public void CreateTwoSubjects_seeds_both_subjects()
    {
        using var services = TestServices.Create();
        var (biology, chemistry) = SeedData.CreateTwoSubjects(services);

        Assert.NotNull(SeedData.GetSubject(services, biology));
        Assert.Equal(2, services.Catalog.GetCandidates(chemistry).Count);
    }

    [Fact]
    public void MarkProgress_updates_subject_statistics()
    {
        using var services = TestServices.Create();
        var (subjectId, _) = SeedData.CreateBiology(services);

        SeedData.MarkProgress(services, subjectId, correct: 2, incorrect: 1);

        var stats = services.Catalog.ListSubjectStats().Single(s => s.SubjectId == subjectId);
        Assert.Equal(2, stats.CorrectCount);
        Assert.Equal(1, stats.IncorrectCount);
        Assert.Equal(4, stats.TotalQuestions);
    }
}

/// <summary>Helper tạo AppServices trên DB tạm cho test không cần UI.</summary>
internal static class TestServices
{
    public static AppServices Create()
    {
        var path = Path.Combine(Path.GetTempPath(), "MyStudyApp.Automation.Tests", $"{Guid.NewGuid():N}.db");
        return AppServices.Create(path);
    }
}
