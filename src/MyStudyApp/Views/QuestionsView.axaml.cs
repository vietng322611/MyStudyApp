using Avalonia.Controls;
using MyStudyApp.ViewModels;

namespace MyStudyApp.Views;

public partial class QuestionsView : UserControl
{
    public QuestionsView()
    {
        InitializeComponent();
        DataContextChanged += OnDataContextChanged;
    }

    private void OnDataContextChanged(object? sender, EventArgs e)
    {
        if (DataContext is QuestionsViewModel vm)
        {
            vm.ExportHandler = (rows, name) => ExportPicker.SaveAsync(this, rows, name);
        }
    }
}
