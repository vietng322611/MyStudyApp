using MyStudyApp.Core.Study;
using Xunit;

namespace MyStudyApp.Core.Tests;

public sealed class QuestionValidatorTests
{
    [Fact]
    public void ValidateQuestion_ValidInput_Passes()
    {
        var result = QuestionValidator.ValidateQuestion("What is 2+2?", null, new[] { "1", "2", "3", "4" }, 3);
        Assert.True(result.IsValid);
    }

    [Fact]
    public void ValidateContent_Empty_Fails()
    {
        Assert.False(QuestionValidator.ValidateContent("   ").IsValid);
        Assert.True(QuestionValidator.ValidateContent("ok").IsValid);
    }

    [Fact]
    public void ValidateContent_OverMaxLength_Fails()
    {
        var result = QuestionValidator.ValidateContent(new string('x', QuestionValidator.MaxContentLength + 1));
        Assert.True(result.HasError(QuestionValidator.FieldContent));
    }

    [Fact]
    public void ValidateContent_ExactlyMaxLength_Passes()
    {
        Assert.True(QuestionValidator.ValidateContent(new string('x', QuestionValidator.MaxContentLength)).IsValid);
    }

    [Fact]
    public void ValidateOptions_RequiresExactlyFour()
    {
        Assert.True(QuestionValidator.ValidateOptions(new[] { "a", "b", "c" }, 0).HasError(QuestionValidator.FieldOptions));
        Assert.True(QuestionValidator.ValidateOptions(new[] { "a", "b", "c", "d", "e" }, 0).HasError(QuestionValidator.FieldOptions));
        Assert.True(QuestionValidator.ValidateOptions(new[] { "a", "b", "c", "d" }, 0).IsValid);
    }

    [Fact]
    public void ValidateOptions_EmptyOption_FailsOnThatField()
    {
        var result = QuestionValidator.ValidateOptions(new[] { "a", "  ", "c", "d" }, 0);
        Assert.True(result.HasError(QuestionValidator.OptionField(1)));
    }

    [Fact]
    public void ValidateOptions_OverMaxLength_Fails()
    {
        var tooLong = new string('x', QuestionValidator.MaxOptionLength + 1);
        var result = QuestionValidator.ValidateOptions(new[] { "a", "b", "c", tooLong }, 0);
        Assert.True(result.HasError(QuestionValidator.OptionField(3)));
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(4)]
    public void ValidateOptions_CorrectIndexOutOfRange_Fails(int index)
    {
        Assert.True(QuestionValidator.ValidateOptions(new[] { "a", "b", "c", "d" }, index).HasError(QuestionValidator.FieldCorrectOption));
    }

    [Fact]
    public void ValidateOptions_NoCorrectSelected_Fails()
    {
        Assert.True(QuestionValidator.ValidateOptions(new[] { "a", "b", "c", "d" }, null).HasError(QuestionValidator.FieldCorrectOption));
    }

    [Fact]
    public void ValidateExplanation_OverMaxLength_Fails()
    {
        var ok = new string('x', QuestionValidator.MaxExplanationLength);
        Assert.True(QuestionValidator.ValidateExplanation(ok).IsValid);
        Assert.False(QuestionValidator.ValidateExplanation(ok + "x").IsValid);
        Assert.True(QuestionValidator.ValidateExplanation(null).IsValid);
    }

    [Fact]
    public void ValidateSubjectName_EmptyOrTooLong_Fails()
    {
        Assert.False(QuestionValidator.ValidateSubjectName("").IsValid);
        Assert.False(QuestionValidator.ValidateSubjectName(new string('x', QuestionValidator.MaxSubjectNameLength + 1)).IsValid);
        Assert.True(QuestionValidator.ValidateSubjectName("  Biology  ").IsValid);
    }

    [Fact]
    public void ValidateSubjectNameUnique_IgnoresCaseAndWhitespace()
    {
        var existing = new[] { "Biology", "Math" };
        Assert.False(QuestionValidator.ValidateSubjectNameUnique("  biology ", existing).IsValid);
        Assert.True(QuestionValidator.ValidateSubjectNameUnique("History", existing).IsValid);
    }

    [Fact]
    public void ValidationResult_FirstMessage_ReturnsFieldMessage()
    {
        var result = QuestionValidator.ValidateQuestion(null, null, new[] { "", "", "", "" }, null);
        Assert.NotNull(result.FirstMessage(QuestionValidator.FieldContent));
        Assert.Contains(result.Errors, e => e.Field == QuestionValidator.OptionField(0));
    }
}
