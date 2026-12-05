using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Avalonia.Markup.Xaml.Styling;
using Avalonia.Threading;
using MyStudyApp.Services;
using MyStudyApp.ViewModels;
using MyStudyApp.Views;

namespace MyStudyApp;

public class App : Application
{
    private AppServices? _services;

    public override void Initialize()
    {
        StartupClock.Mark("app.initialize begin");
        AvaloniaXamlLoader.Load(this);
        StartupClock.Mark("app.xaml loaded");

        if (MotionSettings.AnimationsEnabled)
        {
            Styles.Add(new StyleInclude(new Uri("avares://MyStudyApp/"))
            {
                Source = new Uri("avares://MyStudyApp/Styles/Motion.axaml")
            });
        }

        StartupClock.Mark("app.initialize end");
    }

    public override void OnFrameworkInitializationCompleted()
    {
        StartupClock.Mark("framework init begin");

        AppDomain.CurrentDomain.UnhandledException += (_, e) =>
            AppLog.Error("Unhandled domain exception.", e.ExceptionObject as Exception);

        TaskScheduler.UnobservedTaskException += (_, e) =>
        {
            AppLog.Error("Unobserved task exception.", e.Exception);
            e.SetObserved();
        };

        // Dọn log cũ không nằm trên đường khởi động: nó chỉ chạm đĩa mà cửa sổ chưa cần.
        _ = Task.Run(AppLog.PruneOldFiles);

        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            try
            {
                _services = AppServices.Create();
                StartupClock.Mark("database ready");

                desktop.MainWindow = new MainWindow
                {
                    DataContext = new MainWindowViewModel(_services)
                };
                StartupClock.Mark("main window built");
            }
            catch (Exception ex)
            {
                AppLog.Error("Startup failed.", ex);
                ShowError(ex);
                desktop.Shutdown(1);
                return;
            }

            desktop.ShutdownRequested += (_, _) =>
            {
                AppLog.Info("Application stopping.");
                _services?.Dispose();
            };

            ErrorReporter.Handler = ShowError;
        }

        base.OnFrameworkInitializationCompleted();
        StartupClock.Mark("framework init end");
    }

    private void ShowError(Exception ex)
    {
        try
        {
            var owner = (ApplicationLifetime as IClassicDesktopStyleApplicationLifetime)?.MainWindow;
            var dialog = new ErrorDialog(ex.Message);
            if (owner is not null && owner.IsVisible)
            {
                dialog.ShowDialog(owner);
            }
            else
            {
                dialog.Show();
            }
        }
        catch
        {
            // Never let error reporting crash the error path.
        }
    }
}
