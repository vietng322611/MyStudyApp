using System.Globalization;
using Avalonia.Logging;

namespace MyStudyApp.Services;

/// <summary>Ghi cảnh báo của Avalonia (đặc biệt là lỗi binding) vào file log.</summary>
public sealed class AvaloniaLogSink : ILogSink
{
    public static AvaloniaLogSink Instance { get; } = new();

    public bool IsEnabled(LogEventLevel level, string area) => level >= LogEventLevel.Warning;

    public void Log(LogEventLevel level, string area, object? source, string messageTemplate)
        => Log(level, area, source, messageTemplate, Array.Empty<object?>());

    public void Log(LogEventLevel level, string area, object? source, string messageTemplate, params object?[] propertyValues)
    {
        if (!IsEnabled(level, area))
        {
            return;
        }

        var message = propertyValues.Length == 0
            ? messageTemplate
            : string.Format(CultureInfo.InvariantCulture, messageTemplate, propertyValues);

        AppLog.Write(level.ToString().ToUpperInvariant(), $"[{area}] {message}");
    }
}
