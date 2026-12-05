using System.Text;
using ClosedXML.Excel;
using MyStudyApp.Data.Import;
using Xunit;

namespace MyStudyApp.Core.Tests;

public class CsvParserTests
{
    [Fact]
    public void Parse_ReadsHeaderAndRows()
    {
        var rows = CsvParser.Parse("a,b\n1,2\n3,4");

        Assert.Equal(3, rows.Count);
        Assert.Equal(new[] { "a", "b" }, rows[0].Fields);
        Assert.Equal(new[] { "3", "4" }, rows[2].Fields);
        Assert.Equal(1, rows[0].LineNumber);
    }

    [Fact]
    public void Parse_HandlesQuotedFieldsWithCommasAndEscapedQuotes()
    {
        var rows = CsvParser.Parse("a,\"b,c\"\n\"say \"\"hi\"\"\",2");

        Assert.Equal("b,c", rows[0].Fields[1]);
        Assert.Equal("say \"hi\"", rows[1].Fields[0]);
    }

    [Fact]
    public void Parse_HandlesEmbeddedNewlines()
    {
        var rows = CsvParser.Parse("a,b\n\"line1\nline2\",2");

        Assert.Equal(2, rows.Count);
        Assert.Equal("line1\nline2", rows[1].Fields[0]);
    }

    [Fact]
    public void Parse_StripsUtf8Bom()
    {
        var rows = CsvParser.Parse("\uFEFFsubject,question");

        Assert.Equal("subject", rows[0].Fields[0]);
    }

    [Fact]
    public void Write_RoundTripsThroughParse()
    {
        var text = CsvParser.Write(new[]
        {
            new[] { "subject", "question" },
            new[] { "a, inc", "say \"hi\"" }
        });

        var rows = CsvParser.Parse(text);

        Assert.Equal(2, rows.Count);
        Assert.Equal("a, inc", rows[1].Fields[0]);
        Assert.Equal("say \"hi\"", rows[1].Fields[1]);
    }
}

public class QuestionImportTests
{
    private static readonly string[] Headers =
    {
        "Subject", "Question", "OptionA", "OptionB", "OptionC", "OptionD", "CorrectOption", "Explanation"
    };

    private static string Csv(params string[][] rows)
        => CsvParser.Write(new[] { Headers }.Concat(rows));

    private static string[] GoodRow(string question = "Which organ produces insulin?")
        => new[] { "Biology", question, "Liver", "Pancreas", "Kidney", "Spleen", "B", "Beta cells." };

    [Fact]
    public void Read_AcceptsValidTemplate()
    {
        var preview = CsvQuestionImporter.Read(Csv(GoodRow()));

        Assert.Equal(1, preview.TotalRows);
        Assert.Equal(1, preview.ValidCount);
        Assert.Equal(0, preview.ErrorCount);
        Assert.True(preview.CanImport);

        var row = preview.Rows[0];
        Assert.Equal("Biology", row.SubjectName);
        Assert.Equal("B", row.CorrectLetter);
        Assert.Equal(1, row.CorrectIndex);
    }

    [Fact]
    public void Read_RejectsMissingRequiredHeader()
    {
        var preview = CsvQuestionImporter.Read("subject,question\nBiology,What?");

        Assert.Single(preview.Rows);
        Assert.Equal(1, preview.ErrorCount);
        Assert.False(preview.CanImport);
        Assert.Contains("Missing required column", preview.Rows[0].ErrorText);
    }

    [Fact]
    public void Read_ReportsInvalidCorrectOption()
    {
        var row = GoodRow();
        row[6] = "E";

        var preview = CsvQuestionImporter.Read(Csv(row));

        Assert.Equal(1, preview.ErrorCount);
        Assert.Contains("CorrectOption must be", preview.Rows[0].ErrorText);
    }

    [Fact]
    public void Read_ReportsEmptyOption()
    {
        var row = GoodRow();
        row[4] = "";

        var preview = CsvQuestionImporter.Read(Csv(row));

        Assert.Equal(1, preview.ErrorCount);
        Assert.False(preview.CanImport);
    }

    [Fact]
    public void Read_ReportsTooLongQuestion()
    {
        var preview = CsvQuestionImporter.Read(Csv(GoodRow(new string('x', 2001))));

        Assert.Equal(1, preview.ErrorCount);
    }

    [Fact]
    public void Read_IsAllOrNothing_WhenOneRowFails()
    {
        var bad = GoodRow("Bad row");
        bad[6] = "Z";

        var preview = CsvQuestionImporter.Read(Csv(GoodRow(), bad));

        Assert.Equal(2, preview.TotalRows);
        Assert.Equal(1, preview.ValidCount);
        Assert.Equal(1, preview.ErrorCount);
        Assert.False(preview.CanImport);
    }

    [Fact]
    public void Read_AcceptsLowercaseCorrectOption()
    {
        var row = GoodRow();
        row[6] = "d";

        var preview = CsvQuestionImporter.Read(Csv(row));

        Assert.True(preview.Rows[0].IsValid);
        Assert.Equal("D", preview.Rows[0].CorrectLetter);
    }

    [Fact]
    public void QuestionImporter_ReadsCsvByExtension()
    {
        var path = Path.Combine(Path.GetTempPath(), $"mystudy-{Guid.NewGuid():N}.csv");
        File.WriteAllText(path, Csv(GoodRow()), new UTF8Encoding(false));

        try
        {
            var preview = QuestionImporter.Read(path);
            Assert.True(preview.CanImport);
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public void QuestionImporter_RejectsLegacyXls()
    {
        var path = Path.Combine(Path.GetTempPath(), $"mystudy-{Guid.NewGuid():N}.xls");
        File.WriteAllText(path, "x");

        try
        {
            Assert.Throws<NotSupportedException>(() => QuestionImporter.Read(path));
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public void XlsxImporter_ReadsFirstSheet()
    {
        var path = Path.Combine(Path.GetTempPath(), $"mystudy-{Guid.NewGuid():N}.xlsx");

        using (var workbook = new XLWorkbook())
        {
            var sheet = workbook.AddWorksheet("Questions");
            for (var column = 0; column < Headers.Length; column++)
            {
                sheet.Cell(1, column + 1).Value = Headers[column];
            }

            var good = GoodRow();
            for (var column = 0; column < good.Length; column++)
            {
                sheet.Cell(2, column + 1).Value = good[column];
            }

            // Blank row must be skipped rather than reported as an error.
            sheet.Cell(4, 1).Value = "Biology";
            sheet.Cell(4, 2).Value = "Second question?";
            sheet.Cell(4, 3).Value = "1";
            sheet.Cell(4, 4).Value = "2";
            sheet.Cell(4, 5).Value = "3";
            sheet.Cell(4, 6).Value = "4";
            sheet.Cell(4, 7).Value = "A";

            workbook.SaveAs(path);
        }

        try
        {
            var preview = QuestionImporter.Read(path);

            Assert.Equal(2, preview.TotalRows);
            Assert.Equal(2, preview.ValidCount);
            Assert.Equal(0, preview.ErrorCount);
            Assert.True(preview.CanImport);
            Assert.Equal(2, preview.Rows[0].LineNumber);
            Assert.Equal(4, preview.Rows[1].LineNumber);
        }
        finally
        {
            File.Delete(path);
        }
    }
}
