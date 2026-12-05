using ClosedXML.Excel;

namespace MyStudyApp.Data.Import;

/// <summary>
/// Đọc sheet đầu tiên của file .xlsx theo cùng template với CSV.
/// Ô công thức lấy giá trị đã tính; dòng trống bị bỏ qua.
/// </summary>
public static class XlsxQuestionImporter
{
    public static ImportPreview Read(string path)
    {
        using var workbook = new XLWorkbook(path);
        var sheet = workbook.Worksheets.First();

        var rows = new List<(int LineNumber, IReadOnlyList<string> Fields)>();
        var firstRow = sheet.FirstRowUsed();
        if (firstRow is null)
        {
            return CsvQuestionImporter.ReadRows(rows);
        }

        var lastColumn = sheet.LastColumnUsed()?.ColumnNumber() ?? 0;
        var lastRow = sheet.LastRowUsed()!.RowNumber();

        for (var rowNumber = firstRow.RowNumber(); rowNumber <= lastRow; rowNumber++)
        {
            var fields = new List<string>(lastColumn);
            var hasContent = false;

            for (var column = 1; column <= lastColumn; column++)
            {
                var text = ReadCell(sheet.Cell(rowNumber, column));
                if (!string.IsNullOrWhiteSpace(text))
                {
                    hasContent = true;
                }

                fields.Add(text);
            }

            if (!hasContent)
            {
                continue;
            }

            rows.Add((rowNumber, fields));
        }

        return CsvQuestionImporter.ReadRows(rows);
    }

    private static string ReadCell(IXLCell cell)
    {
        try
        {
            // CachedValue lấy kết quả công thức đã tính thay vì công thức thô.
            return cell.HasFormula
                ? cell.CachedValue.ToString() ?? string.Empty
                : cell.GetFormattedString() ?? string.Empty;
        }
        catch
        {
            return cell.GetString() ?? string.Empty;
        }
    }
}
