using Avalonia.Controls;
using MyStudyApp.ViewModels;

namespace MyStudyApp.Views;

public partial class SubjectsView : UserControl
{
    public SubjectsView()
    {
        InitializeComponent();
        DataContextChanged += OnDataContextChanged;
    }

    private void OnDataContextChanged(object? sender, EventArgs e)
    {
        if (DataContext is SubjectsViewModel vm)
        {
            vm.ExportHandler = (rows, name) => ExportPicker.SaveAsync(this, rows, name);
        }
    }
}
