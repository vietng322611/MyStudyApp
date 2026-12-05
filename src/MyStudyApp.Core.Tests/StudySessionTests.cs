using MyStudyApp.Core.Models;
using MyStudyApp.Core.Study;
using Xunit;

namespace MyStudyApp.Core.Tests;

public sealed class AnswerEvaluatorTests
{
    private static List<AnswerOption> BuildOptions(int correctId = 2) =>
        Enumerable.Range(1, 4)
            .Select(order => new AnswerOption
            {
                AnswerOptionId = order,
                QuestionId = 10,
                Content = $"Option {order}",
                DisplayOrder = order,
                IsCorrect = order == correctId
            })
            .ToList();

    [Fact]
    public void Evaluate_CorrectSelection_IsCorrect()
    {
        var result = AnswerEvaluator.Evaluate(BuildOptions(2), 2);

        Assert.True(result.IsCorrect);
        Assert.Equal(QuestionStatus.Correct, result.Status);
        Assert.Equal(2, result.CorrectAnswerOptionId);
    }

    [Fact]
    public void Evaluate_WrongSelection_IsIncorrect()
    {
        var result = AnswerEvaluator.Evaluate(BuildOptions(2), 4);

        Assert.False(result.IsCorrect);
        Assert.Equal(QuestionStatus.Incorrect, result.Status);
        Assert.Equal(2, result.CorrectAnswerOptionId);
        Assert.Equal(4, result.SelectedAnswerOptionId);
    }

    [Fact]
    public void Evaluate_ThrowsWhenNoCorrectOption()
    {
        var options = BuildOptions();
        options.ForEach(o => o.IsCorrect = false);

        Assert.Throws<InvalidOperationException>(() => AnswerEvaluator.Evaluate(options, 1));
    }

    [Fact]
    public void Evaluate_ThrowsWhenMultipleCorrectOptions()
    {
        var options = BuildOptions();
        options[0].IsCorrect = true;

        Assert.Throws<InvalidOperationException>(() => AnswerEvaluator.Evaluate(options, 1));
    }

    [Fact]
    public void Evaluate_ThrowsWhenSelectionNotInQuestion()
    {
        Assert.Throws<ArgumentException>(() => AnswerEvaluator.Evaluate(BuildOptions(), 99));
    }
}

public sealed class StudySessionTests
{
    private sealed class RecordingProgressStore : IProgressStore
    {
        public List<(int QuestionId, QuestionStatus Status, DateTime At)> Saves { get; } = new();

        public void Save(int questionId, QuestionStatus status, DateTime answeredAtUtc)
            => Saves.Add((questionId, status, answeredAtUtc));
    }

    private static Question BuildQuestion(int id, int correctId) => new()
    {
        QuestionId = id,
        SubjectId = 1,
        Content = $"Question {id}",
        Options =
        {
            new AnswerOption { AnswerOptionId = id * 10 + 1, QuestionId = id, Content = "A", DisplayOrder = 1, IsCorrect = correctId == 1 },
            new AnswerOption { AnswerOptionId = id * 10 + 2, QuestionId = id, Content = "B", DisplayOrder = 2, IsCorrect = correctId == 2 },
            new AnswerOption { AnswerOptionId = id * 10 + 3, QuestionId = id, Content = "C", DisplayOrder = 3, IsCorrect = correctId == 3 },
            new AnswerOption { AnswerOptionId = id * 10 + 4, QuestionId = id, Content = "D", DisplayOrder = 4, IsCorrect = correctId == 4 }
        }
    };

    [Fact]
    public void Submit_SavesProgressImmediately()
    {
        var store = new RecordingProgressStore();
        var session = new StudySession(new[] { BuildQuestion(1, 2) }, store);

        var evaluation = session.Submit(12);

        Assert.NotNull(evaluation);
        Assert.True(evaluation!.Value.IsCorrect);
        var save = Assert.Single(store.Saves);
        Assert.Equal(1, save.QuestionId);
        Assert.Equal(QuestionStatus.Correct, save.Status);
    }

    [Fact]
    public void Submit_SameQuestionTwice_OnlyCountedOnce()
    {
        var store = new RecordingProgressStore();
        var session = new StudySession(new[] { BuildQuestion(1, 2) }, store);

        Assert.NotNull(session.Submit(12));
        Assert.Null(session.Submit(12));
        Assert.Single(store.Saves);
    }

    [Fact]
    public void Counts_AndAccuracy_ReflectAnswers()
    {
        var store = new RecordingProgressStore();
        var session = new StudySession(new[] { BuildQuestion(1, 1), BuildQuestion(2, 2) }, store);

        session.Submit(11); // correct
        session.MoveNext();
        session.Submit(24); // wrong

        Assert.Equal(1, session.CorrectCount);
        Assert.Equal(1, session.IncorrectCount);
        Assert.Equal(50d, session.AccuracyPercent);
        Assert.True(session.IsComplete);
    }

    [Fact]
    public void Accuracy_UsesOneDecimalPlace()
    {
        var store = new RecordingProgressStore();
        var questions = Enumerable.Range(1, 3).Select(id => BuildQuestion(id, 1)).ToList();
        var session = new StudySession(questions, store);

        session.Submit(11);
        session.MoveNext();
        session.Submit(21);
        session.MoveNext();
        session.Submit(34); // wrong

        Assert.Equal(66.7d, session.AccuracyPercent);
    }

    [Fact]
    public void MoveNext_StopsAtLastQuestion()
    {
        var store = new RecordingProgressStore();
        var session = new StudySession(new[] { BuildQuestion(1, 1) }, store);

        Assert.False(session.MoveNext());
        Assert.Equal(0, session.CurrentIndex);
    }

    [Fact]
    public void Submit_ForeignOption_Throws()
    {
        var session = new StudySession(new[] { BuildQuestion(1, 1) }, new RecordingProgressStore());
        Assert.Throws<ArgumentException>(() => session.Submit(999));
    }
}
