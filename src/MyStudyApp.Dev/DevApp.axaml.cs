using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using MyStudyApp.Dev.Views;

namespace MyStudyApp.Dev;

/// <summary>
/// App riêng của cửa sổ dev. Nó chỉ nạp style/resource của MyStudyApp rồi mở cửa sổ điều khiển
/// của cửa sổ dev — không can thiệp gì vào app sản phẩm.
/// </summary>
public sealed class DevApp : Application
{
    public override void Initialize() => AvaloniaXamlLoader.Load(this);

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            desktop.MainWindow = new DevWindow();
        }

        base.OnFrameworkInitializationCompleted();
    }
}
