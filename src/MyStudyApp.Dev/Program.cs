using Avalonia;

namespace MyStudyApp.Dev;

/// <summary>
/// cửa sổ dev: một ứng dụng Avalonia riêng để bấm thử từng màn của MyStudyApp.
/// KHÔNG thuộc app sản phẩm — MyStudyApp không tham chiếu project này.
/// </summary>
internal static class Program
{
    [STAThread]
    public static void Main(string[] args) => BuildAvaloniaApp()
        .StartWithClassicDesktopLifetime(args);

    public static AppBuilder BuildAvaloniaApp()
        => AppBuilder.Configure<DevApp>()
            .UsePlatformDetect()
            .LogToTrace();
}
