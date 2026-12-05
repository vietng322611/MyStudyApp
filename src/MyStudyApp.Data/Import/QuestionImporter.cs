namespace MyStudyApp.Data.Import;

/// <summary>Chọn bộ đọc theo phần mở rộng file: .csv (text) hoặc .xlsx (Excel).</summary>
public static class QuestionImporter
{
    public static ImportPreview Read(string path)
    {
        var extension = Path.GetExtension(path);

        if (extension.Equals(".xlsx", StringComparison.OrdinalIgnoreCase))
        {
            return XlsxQuestionImporter.Read(path);
        }

        if (extension.Equals(".xls", StringComparison.OrdinalIgnoreCase))
        {
            throw new NotSupportedException("Legacy .xls files are not supported. Save the workbook as .xlsx or .csv.");
        }

        return CsvQuestionImporter.Read(File.ReadAllText(path));
    }
}
