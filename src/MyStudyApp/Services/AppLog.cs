using System.Text;

namespace MyStudyApp.Services;

/// <summary>Ghi log ra %LocalAppData%\MyStudyApp\logs\app-&lt;yyyyMMdd&gt;.HMMMM.log, giữ 7 file gần nhất.</summary>
public static class AppLog
{
    private const int MaxFiles = 7;

    private static readonly object Gate = new();

    public static string LogDirectory { get; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "MyStudyApp",
        "logs");

    public static string CurrentFilePath { get; } = Path.Combine(
        LogDirectory,
        $"app-{DateTime.Now:yyyyMMdd}.H{DateTime.Now.Hour}MMM.log");

    public static void Info(string message) => Write("INFO", message, null);

    public static void Error(string message, Exception? exception = null) => Write("ERROR", message, exception);

    /// <summary>Ghi một dòng thô với mức log cho trước (dùng cho Avalonia log sink).</summary>
    public static void Write(string level, string message) => Write(level, message, null);

    /// <summary>Giữ 7 file log gần nhất, xoá phần còn lại.</summary>
    public static void PruneOldFiles()
    {
        try
        {
            if (!Directory.Exists(LogDirectory))
            {
                return;
            }

            foreach (var file in Directory.GetFiles(LogDirectory, "app-*.log")
                         .OrderByDescending(f => f, StringComparer.OrdinalIgnoreCase)
                         .Skip(MaxFiles))
            {
                File.Delete(file);
            }
        }
        catch
        {
            // Logging must never take the app down.
        }
    }

    private static void Write(string level, string message, Exception? exception)
    {
        try
        {
            Directory.CreateDirectory(LogDirectory);
            var builder = new StringBuilder()
                .Append(DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff"))
                .Append(' ')
                .Append(level)
                .Append(' ')
                .Append(message);

            if (exception is not null)
            {
                builder.AppendLine().Append(exception);
            }

            lock (Gate)
            {
                File.AppendAllText(CurrentFilePath, builder.AppendLine().ToString());
            }
        }
        catch
        {
            // Logging must never take the app down.
        }
    }
}
