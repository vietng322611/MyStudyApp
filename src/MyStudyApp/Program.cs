using Avalonia;
using Avalonia.Logging;
using MyStudyApp.Services;

namespace MyStudyApp;

internal static class Program
{
    [STAThread]
    public static void Main(string[] args)
    {
        AppBuilder.Configure<App>()
            .UsePlatformDetect()
            .LogToTrace()
            .AfterSetup(_ => Logger.Sink = AvaloniaLogSink.Instance)
            .StartWithClassicDesktopLifetime(args);
    }
}
