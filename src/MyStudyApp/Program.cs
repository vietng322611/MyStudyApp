using Avalonia;
using Avalonia.Logging;
using MyStudyApp.Services;

namespace MyStudyApp;

internal static class Program
{
    [STAThread]
    public static void Main(string[] args)
    {
        StartupClock.Mark("Main entered");

        AppBuilder.Configure<App>()
            .UsePlatformDetect()
            .LogToTrace()
            .AfterSetup(_ =>
            {
                Logger.Sink = AvaloniaLogSink.Instance;
                StartupClock.Mark("Avalonia setup done");
            })
            .StartWithClassicDesktopLifetime(args);
    }
}
