using Avalonia.Controls;
using Avalonia.Input;
using MyStudyApp.ViewModels;

namespace MyStudyApp.Views;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
    }

    /// <summary>Shortcut map: Ctrl+1/2/3 tabs, Ctrl+N new question, Ctrl+I import.</summary>
    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (DataContext is MainWindowViewModel shell && ShellKeyRouter.Handle(shell, e))
        {
            e.Handled = true;
            return;
        }

        base.OnKeyDown(e);
    }
}
