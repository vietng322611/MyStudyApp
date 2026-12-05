using MyStudyApp.Core.Study;
using Xunit;

namespace MyStudyApp.Core.Tests;

public sealed class QuizSelectorTests
{
    [Fact]
    public void SelectRandom_ReturnsRequestedCount()
    {
        var ids = Enumerable.Range(1, 20).ToList();
        var result = QuizSelector.SelectRandom(ids, 5, new Random(42));

        Assert.Equal(5, result.Count);
        Assert.Equal(5, result.Distinct().Count());
        Assert.All(result, id => Assert.Contains(id, ids));
    }

    [Fact]
    public void SelectRandom_ClampsToAvailableCount()
    {
        var ids = new List<int> { 1, 2, 3 };
        var result = QuizSelector.SelectRandom(ids, 30, new Random(1));

        Assert.Equal(3, result.Count);
        Assert.Equal(new[] { 1, 2, 3 }, result.OrderBy(x => x));
    }

    [Fact]
    public void SelectRandom_DropsDuplicatesInInput()
    {
        var ids = new List<int> { 1, 1, 2, 2, 3 };
        var result = QuizSelector.SelectRandom(ids, 10, new Random(7));

        Assert.Equal(3, result.Count);
        Assert.Equal(3, result.Distinct().Count());
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    public void SelectRandom_CountZeroOrNegative_ReturnsEmpty(int count)
    {
        Assert.Empty(QuizSelector.SelectRandom(new[] { 1, 2, 3 }, count));
    }

    [Fact]
    public void SelectReviewPriority_PutsWrongAndUnansweredFirst()
    {
        var candidates = new List<QuizCandidate>
        {
            new(1, QuestionStatus.Correct),
            new(2, QuestionStatus.Correct),
            new(3, QuestionStatus.Incorrect),
            new(4, QuestionStatus.Unanswered)
        };

        var result = QuizSelector.SelectReviewPriority(candidates, 2, new Random(3));

        Assert.Equal(2, result.Count);
        Assert.Contains(result, id => id is 3 or 4);
        Assert.DoesNotContain(result, id => id is 1 or 2);
    }

    [Fact]
    public void SelectReviewPriority_FillsWithCorrectWhenNotEnoughPriority()
    {
        var candidates = new List<QuizCandidate>
        {
            new(1, QuestionStatus.Correct),
            new(2, QuestionStatus.Correct),
            new(3, QuestionStatus.Incorrect)
        };

        var result = QuizSelector.SelectReviewPriority(candidates, 3, new Random(5));

        Assert.Equal(3, result.Count);
        Assert.Contains(3, result);
        Assert.Equal(3, result.Distinct().Count());
    }

    [Fact]
    public void SelectReviewPriority_NeverRepeatsQuestion()
    {
        var candidates = Enumerable.Range(1, 10)
            .Select((id, index) => new QuizCandidate(id, index % 2 == 0 ? QuestionStatus.Correct : QuestionStatus.Incorrect))
            .ToList();

        var result = QuizSelector.SelectReviewPriority(candidates, 10, new Random(11));

        Assert.Equal(10, result.Count);
        Assert.Equal(10, result.Distinct().Count());
    }

    [Fact]
    public void SelectReviewPriority_ClampsToAvailable()
    {
        var candidates = new List<QuizCandidate> { new(1, QuestionStatus.Correct) };
        Assert.Single(QuizSelector.SelectReviewPriority(candidates, 100));
    }

    [Fact]
    public void Select_DispatchesByMode()
    {
        var candidates = new List<QuizCandidate>
        {
            new(1, QuestionStatus.Correct),
            new(2, QuestionStatus.Incorrect)
        };

        Assert.Equal(2, QuizSelector.Select(StudyMode.Random, candidates, 2, new Random(2)).Count);
        Assert.Equal(2, QuizSelector.Select(StudyMode.ReviewPriority, candidates, 2, new Random(2)).Count);
    }
}
