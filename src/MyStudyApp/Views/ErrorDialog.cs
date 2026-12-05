using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;
using MyStudyApp.Services;

namespace MyStudyApp.Views;

/// <summary>Hộp thoại lỗi không phục hồi được: "Something went wrong" + nút mở thư mục log.</summary>
public sealed class ErrorDialog : Window
{
    public ErrorDialog(string details)
    {
        Title = "MyStudy";
        Width = 460;
        SizeToContent = SizeToContent.Height;
        CanResize = false;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;

        var openLogs = new Button { Content = "Open log folder" };
        openLogs.Click += (_, _) => OpenLogFolder();

        var close = new Button { Content = "Close", Classes = { "primary" } };
        close.Click += (_, _) => Close();

        Content = new Border
        {
            Padding = new Avalonia.Thickness(24),
            Child = new StackPanel
            {
                Spacing = 12,
                Children =
                {
                    new TextBlock
                    {
                        Text = "Something went wrong",
                        FontSize = 20,
                        FontWeight = FontWeight.SemiBold
                    },
                    new TextBlock
                    {
                        Text = "The error was written to the log file. You can keep using the app.",
                        TextWrapping = TextWrapping.Wrap
                    },
                    new SelectableTextBlock
                    {
                        Text = details,
                        FontSize = 12,
                        TextWrapping = TextWrapping.Wrap,
                        MaxHeight = 160,
                        Opacity = 0.75
                    },
                    new StackPanel
                    {
                        Orientation = Orientation.Horizontal,
                        HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Right,
                        Spacing = 8,
                        Children = { openLogs, close }
                    }
                }
            }
        };
    }

    private static void OpenLogFolder()
    {
        try
        {
            Directory.CreateDirectory(AppLog.LogDirectory);
            System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
            {
                FileName = AppLog.LogDirectory,
                UseShellExecute = true
            });
        }
        catch
        {
            // Nothing useful left to do.
        }
    }
}
