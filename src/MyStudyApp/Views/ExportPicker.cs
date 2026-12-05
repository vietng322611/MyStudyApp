using Avalonia;
using Avalonia.Controls;
using Avalonia.Platform.Storage;
using MyStudyApp.Data.Export;
using MyStudyApp.Services;

namespace MyStudyApp.Views;

/// <summary>
/// Hộp thoại lưu file + ghi ra csv/xlsx. Dùng chung cho các màn có nút Export,
/// vì VM không truy cập được StorageProvider.
/// </summary>
internal static class ExportPicker
{
    public static async Task SaveAsync(Visual owner, IReadOnlyList<string[]> rows, string suggestedName)
    {
        var storage = TopLevel.GetTopLevel(owner)?.StorageProvider;
        if (storage is null)
        {
            return;
        }

        var file = await storage.SaveFilePickerAsync(new FilePickerSaveOptions
        {
            Title = "Export questions",
            SuggestedFileName = suggestedName,
            DefaultExtension = "csv",
            FileTypeChoices = new[]
            {
                new FilePickerFileType("CSV file") { Patterns = new[] { "*.csv" } },
                new FilePickerFileType("Excel workbook") { Patterns = new[] { "*.xlsx" } }
            }
        });

        if (file?.TryGetLocalPath() is not { } path)
        {
            return;
        }

        try
        {
            if (path.EndsWith(".xlsx", StringComparison.OrdinalIgnoreCase))
            {
                QuestionExporter.WriteXlsx(path, rows);
            }
            else
            {
                await File.WriteAllTextAsync(path, QuestionExporter.ToCsv(rows));
            }

            AppLog.Info($"Exported {rows.Count - 1} question(s) to {path}.");
        }
        catch (Exception ex)
        {
            ErrorReporter.Report(ex);
        }
    }
}
