using Avalonia.Controls;
using Avalonia.Input;
using MyStudyApp.ViewModels;

namespace MyStudyApp.Views;

/// <summary>
/// Bảng phím tắt của shell, tách khỏi <see cref="MainWindow"/> để cửa sổ dev
/// (project riêng, không thuộc app) dùng lại đúng một bản logic.
/// </summary>
public static class ShellKeyRouter
{
    /// <summary>
    /// Xử lý một phím theo bảng shortcut. Trả true nếu đã xử lý (caller set Handled).
    /// </summary>
    public static bool Handle(MainWindowViewModel shell, KeyEventArgs e)
    {
        // Ctrl+1/2/3, Ctrl+N, Ctrl+I luôn có tác dụng.
        if (HandleShortcuts(shell, e))
        {
            return true;
        }

        // Đang gõ trong ô text: không cướp phím.
        if (e.Source is TextBox)
        {
            return false;
        }

        return shell.CurrentPage is StudyViewModel study && HandleStudy(study, e);
    }

    private static bool HandleShortcuts(MainWindowViewModel shell, KeyEventArgs e)
    {
        if (e.KeyModifiers != KeyModifiers.Control)
        {
            return false;
        }

        switch (e.Key)
        {
            case Key.D1:
            case Key.NumPad1:
                shell.ShowSubjectsCommand.Execute(null);
                return true;
            case Key.D2:
            case Key.NumPad2:
                shell.ShowQuestionsCommand.Execute(null);
                return true;
            case Key.D3:
            case Key.I:
                shell.ShowImportCommand.Execute(null);
                return true;
            case Key.N:
                shell.ShowQuestionEditor(null, null);
                return true;
            default:
                return false;
        }
    }

    private static bool HandleStudy(StudyViewModel study, KeyEventArgs e)
    {
        if (e.KeyModifiers != KeyModifiers.None)
        {
            return false;
        }

        if (study.IsSetup)
        {
            if (e.Key == Key.Enter)
            {
                study.StartCommand.Execute(null);
                return true;
            }

            if (e.Key == Key.Escape)
            {
                study.BackToSubjectsCommand.Execute(null);
                return true;
            }
        }

        switch (e.Key)
        {
            case Key.D1:
            case Key.NumPad1:
                study.SelectOptionCommand.Execute("A");
                return true;
            case Key.D2:
            case Key.NumPad2:
                study.SelectOptionCommand.Execute("B");
                return true;
            case Key.D3:
            case Key.NumPad3:
                study.SelectOptionCommand.Execute("C");
                return true;
            case Key.D4:
            case Key.NumPad4:
                study.SelectOptionCommand.Execute("D");
                return true;
            case Key.Enter:
                if (study.IsSubmitted)
                {
                    study.NextCommand.Execute(null);
                }
                else
                {
                    study.CheckCommand.Execute(null);
                }

                return true;
            case Key.Escape:
                study.BackToSubjectsCommand.Execute(null);
                return true;
            default:
                return false;
        }
    }
}
