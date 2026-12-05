using MyStudyApp.Core.Models;
using MyStudyApp.Data.Export;
using MyStudyApp.Data.Import;
using Xunit;

namespace MyStudyApp.Core.Tests;

/// <summary>
/// File xuất ra phải import lại được mà không phải sửa cột — đó là lý do
/// exporter dùng đúng template của importer.
/// </summary>
public sealed class QuestionExporterTests
{
    private static Question MakeQuestion(int subjectId, string content, int correctDisplayOrder, string? explanation = null)
    {
        var question = new Question
        {
            QuestionId = 1,
            SubjectId = subjectId,
            Content = content,
            Explanation = explanation
        };

        for (var i = 1; i <= 4; i++)
        {
            question.Options.Add(new AnswerOption
            {
                AnswerOptionId = i,
                QuestionId = 1,
                Content = $"Option {i}",
                DisplayOrder = i,
                IsCorrect = i == correctDisplayOrder
            });
        }

        return question;
    }

    [Fact]
    public void BuildRows_WritesTemplateHeaderAndCorrectLetter()
    {
        var rows = QuestionExporter.BuildRows(
            new[] { MakeQuestion(7, "What is a cell?", 2, "The unit of life.") },
            new Dictionary<int, string> { [7] = "Biology" });

        Assert.Equal(QuestionExporter.Header, rows[0]);
        var data = rows[1];
        Assert.Equal("Biology", data[0]);
        Assert.Equal("What is a cell?", data[1]);
        Assert.Equal("Option 1", data[2]);
        Assert.Equal("Option 2", data[3]);
        Assert.Equal("B", data[6]);
        Assert.Equal("The unit of life.", data[7]);
    }

    [Fact]
    public void BuildRows_UsesEmptySubjectNameWhenNotSupplied()
    {
        var rows = QuestionExporter.BuildRows(
            new[] { MakeQuestion(9, "Unknown subject?", 1) },
            new Dictionary<int, string>());

        Assert.Equal(string.Empty, rows[1][0]);
        Assert.Equal(string.Empty, rows[1][7]);
    }

    [Fact]
    public void ExportedCsv_ReImportsWithoutErrors()
    {
        var rows = QuestionExporter.BuildRows(
            new[] { MakeQuestion(7, "What is a cell?", 3, "The unit of life.") },
            new Dictionary<int, string> { [7] = "Biology" });

        var preview = CsvQuestionImporter.Read(QuestionExporter.ToCsv(rows));

        Assert.True(preview.CanImport);
        var row = Assert.Single(preview.Rows);
        Assert.Equal("Biology", row.SubjectName);
        Assert.Equal("What is a cell?", row.Content);
        Assert.Equal("C", row.CorrectLetter);
        Assert.Equal("The unit of life.", row.Explanation);
    }

    [Fact]
    public void WriteXlsx_ThenRead_KeepsEveryRow()
    {
        var rows = QuestionExporter.BuildRows(
            new[]
            {
                MakeQuestion(7, "First?", 1),
                MakeQuestion(7, "Second?", 4, "Because.")
            },
            new Dictionary<int, string> { [7] = "Biology" });

        var path = Path.Combine(Path.GetTempPath(), $"mystudy-export-{Guid.NewGuid():N}.xlsx");
        try
        {
            QuestionExporter.WriteXlsx(path, rows);

            var preview = XlsxQuestionImporter.Read(path);

            Assert.True(preview.CanImport);
            Assert.Equal(2, preview.Rows.Count);
            Assert.Equal("First?", preview.Rows[0].Content);
            Assert.Equal("D", preview.Rows[1].CorrectLetter);
            Assert.Equal("Because.", preview.Rows[1].Explanation);
        }
        finally
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
    }
}
