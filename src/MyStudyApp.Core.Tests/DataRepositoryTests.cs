using MyStudyApp.Core.Study;
using MyStudyApp.Data.Database;
using MyStudyApp.Data.Import;
using MyStudyApp.Data.Queries;
using MyStudyApp.Data.Repositories;
using Xunit;

namespace MyStudyApp.Core.Tests;

/// <summary>
/// Kiểm tra tầng Data trên một file SQLite tạm: import all-or-nothing
/// và việc đổi đáp án đúng phải xóa tiến độ cũ của câu hỏi.
/// </summary>
public sealed class RepositoryTests : IDisposable
{
    private readonly string _databasePath;
    private readonly DatabaseManager _database;

    public RepositoryTests()
    {
        _databasePath = Path.Combine(Path.GetTempPath(), $"mystudy-{Guid.NewGuid():N}.db");
        _database = DatabaseManager.OpenDatabase(_databasePath);
    }

    public void Dispose()
    {
        _database.Dispose();
        Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();

        if (File.Exists(_databasePath))
        {
            File.Delete(_databasePath);
        }
    }

    private static ImportPreview PreviewOf(params string[][] rows)
    {
        var headers = new[] { "Subject", "Question", "OptionA", "OptionB", "OptionC", "OptionD", "CorrectOption" };
        var csv = CsvParser.Write(new[] { headers }.Concat(rows));
        return CsvQuestionImporter.Read(csv);
    }

    private static string[] Row(string subject, string correct = "B")
        => new[] { subject, $"Question about {subject}?", "One", "Two", "Three", "Four", correct };

    [Fact]
    public void Import_AddsQuestionsAndCreatesMissingSubjects()
    {
        var repository = new ImportRepository(_database.Connection);
        var preview = PreviewOf(Row("Biology"), Row("Chemistry"), Row("biology"));

        var result = repository.Import(preview);

        Assert.Equal(3, result.QuestionsAdded);
        Assert.Equal(2, result.SubjectsCreated);

        var subjects = new SubjectRepository(_database.Connection).List();
        Assert.Equal(2, subjects.Count);
    }

    [Fact]
    public void Import_IsRejectedWhenPreviewHasErrors()
    {
        var repository = new ImportRepository(_database.Connection);
        var preview = PreviewOf(Row("Biology"), new[] { "Biology", "Bad?", "1", "2", "3", "4", "X" });

        Assert.Throws<InvalidOperationException>(() => repository.Import(preview));

        // Nothing must be written when the preview is invalid.
        Assert.Empty(new SubjectRepository(_database.Connection).List());
    }

    [Fact]
    public void Update_ChangingCorrectAnswerResetsProgress()
    {
        var subjectId = new SubjectRepository(_database.Connection).Add("Physics");
        var questions = new QuestionRepository(_database.Connection);
        var progress = new ProgressRepository(_database.Connection);

        var questionId = questions.Add(subjectId, "Speed of light?", null, 0, "299792458 m/s", "1500 m/s", "343 m/s", "3 m/s");
        progress.Save(questionId, QuestionStatus.Correct, DateTime.UtcNow);
        Assert.Single(new CatalogQueries(_database.Connection).GetCandidates(subjectId));

        questions.Update(questionId, "Speed of light?", null, 1, "299792458 m/s", "1500 m/s", "343 m/s", "3 m/s");

        var candidate = Assert.Single(new CatalogQueries(_database.Connection).GetCandidates(subjectId));
        Assert.Equal(QuestionStatus.Unanswered, candidate.Status);
    }

    [Fact]
    public void ProgressRepository_RoundTripsStatus()
    {
        var subjectId = new SubjectRepository(_database.Connection).Add("Math");
        var questionId = new QuestionRepository(_database.Connection).Add(subjectId, "1+1?", null, 0, "2", "3", "4", "5");
        var progress = new ProgressRepository(_database.Connection);

        var catalog = new CatalogQueries(_database.Connection);

        progress.Save(questionId, QuestionStatus.Incorrect, DateTime.UtcNow);
        Assert.Equal(QuestionStatus.Incorrect, Assert.Single(catalog.GetCandidates(subjectId)).Status);

        progress.Save(questionId, QuestionStatus.Correct, DateTime.UtcNow);
        Assert.Equal(QuestionStatus.Correct, Assert.Single(catalog.GetCandidates(subjectId)).Status);

        progress.Clear(questionId);
        Assert.Equal(QuestionStatus.Unanswered, Assert.Single(catalog.GetCandidates(subjectId)).Status);
    }

    [Fact]
    public void StudySession_WithRealRepository_PersistsProgress()
    {
        var subjectId = new SubjectRepository(_database.Connection).Add("History");
        var questionId = new QuestionRepository(_database.Connection).Add(subjectId, "Year of the moon landing?", null, 0, "1969", "1965", "1972", "1959");
        var questions = new CatalogQueries(_database.Connection).GetQuestions(new[] { questionId });
        var session = new StudySession(questions, new ProgressRepository(_database.Connection));

        var evaluation = session.Submit(session.Current!.Options[0].AnswerOptionId);

        Assert.NotNull(evaluation);
        Assert.True(evaluation!.Value.IsCorrect);
        Assert.Equal(QuestionStatus.Correct, Assert.Single(new CatalogQueries(_database.Connection).GetCandidates(subjectId)).Status);
    }
}
