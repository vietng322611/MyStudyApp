using ClosedXML.Excel;
using MyStudyApp.Core.Models;
using MyStudyApp.Data.Import;

namespace MyStudyApp.Data.Export;

/// <summary>
/// Xuất câu hỏi ra CSV/XLSX theo đúng template nhập vào, nhờ vậy file xuất ra
/// có thể import lại được mà không phải sửa cột.
/// </summary>
public static class QuestionExporter
{
    public static readonly string[] Header =
    {
        "Subject", "Question", "OptionA", "OptionB", "OptionC", "OptionD", "CorrectOption", "Explanation"
    };

    /// <summary>Dựng các dòng dữ liệu; dòng 0 là header.</summary>
    public static List<string[]> BuildRows(
        IEnumerable<Question> questions,
        IReadOnlyDictionary<int, string> subjectNames)
    {
        ArgumentNullException.ThrowIfNull(questions);
        ArgumentNullException.ThrowIfNull(subjectNames);

        var rows = new List<string[]> { Header };
        foreach (var question in questions)
        {
            var options = question.Options.OrderBy(o => o.DisplayOrder).ToList();
            var cells = new string[Header.Length];
            cells[0] = subjectNames.TryGetValue(question.SubjectId, out var name) ? name : string.Empty;
            cells[1] = question.Content;
            for (var i = 0; i < 4; i++)
            {
                cells[2 + i] = i < options.Count ? options[i].Content : string.Empty;
            }

            var correct = options.FirstOrDefault(o => o.IsCorrect);
            cells[6] = correct is null ? string.Empty : ((char)('A' + correct.DisplayOrder - 1)).ToString();
            cells[7] = question.Explanation ?? string.Empty;
            rows.Add(cells);
        }

        return rows;
    }

    public static string ToCsv(IReadOnlyList<string[]> rows) => CsvParser.Write(rows);

    /// <summary>Ghi một sheet duy nhất; giá trị để dạng text nên số/ngày không bị Excel tự đổi.</summary>
    public static void WriteXlsx(string path, IReadOnlyList<string[]> rows)
    {
        ArgumentNullException.ThrowIfNull(rows);

        using var workbook = new XLWorkbook();
        var sheet = workbook.AddWorksheet("Questions");
        for (var row = 0; row < rows.Count; row++)
        {
            var cells = rows[row];
            for (var column = 0; column < cells.Length; column++)
            {
                sheet.Cell(row + 1, column + 1).Value = cells[column];
            }
        }

        if (rows.Count > 0)
        {
            sheet.Row(1).Style.Font.Bold = true;
            sheet.SheetView.FreezeRows(1);
            sheet.Columns().AdjustToContents();
        }

        workbook.SaveAs(path);
    }
}
