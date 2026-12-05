using Avalonia;
using Avalonia.Headless;

[assembly: AvaloniaTestApplication(typeof(MyStudyApp.Ui.Tests.TestAppBuilder))]

namespace MyStudyApp.Ui.Tests;

/// <summary>
/// App builder cho test E2E: dùng chính App của sản phẩm để style / resource / template
/// giống hệt bản chạy thật, nhưng chạy trên nền headless (không mở cửa sổ).
/// </summary>
public static class TestAppBuilder
{
    public static AppBuilder BuildAvaloniaApp()
        => AppBuilder.Configure<MyStudyApp.App>()
            .UseHeadless(new AvaloniaHeadlessPlatformOptions());
}
