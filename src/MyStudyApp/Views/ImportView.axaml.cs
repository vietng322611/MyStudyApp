using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;
using MyStudyApp.Services;
using MyStudyApp.ViewModels;

namespace MyStudyApp.Views;

public partial class ImportView : UserControl
{
    public ImportView()
    {
        InitializeComponent();
        DropZone.AddHandler(DragDrop.DragOverEvent, OnDragOver);
        DropZone.AddHandler(DragDrop.DropEvent, OnDrop);
        DataContextChanged += OnDataContextChanged;
    }

    private void OnDataContextChanged(object? sender, EventArgs e)
    {
        if (DataContext is ImportViewModel vm)
        {
            vm.DownloadTemplateHandler = SaveTemplateAsync;
        }
    }

    /// <summary>Lưu CSV mẫu qua hộp thoại của hệ thống (VM không truy cập StorageProvider được).</summary>
    private async Task SaveTemplateAsync()
    {
        var storage = TopLevel.GetTopLevel(this)?.StorageProvider;
        if (storage is null)
        {
            return;
        }

        var (suggested, content) = ImportViewModel.BuildTemplate();
        var file = await storage.SaveFilePickerAsync(new FilePickerSaveOptions
        {
            Title = "Save CSV template",
            SuggestedFileName = suggested,
            DefaultExtension = "csv",
            FileTypeChoices = new[]
            {
                new FilePickerFileType("CSV file") { Patterns = new[] { "*.csv" } }
            }
        });

        if (file?.TryGetLocalPath() is not { } path)
        {
            return;
        }

        try
        {
            await File.WriteAllTextAsync(path, content);
            AppLog.Info($"Saved CSV template to {path}.");
        }
        catch (Exception ex)
        {
            ErrorReporter.Report(ex);
        }
    }

    private static void OnDragOver(object? sender, DragEventArgs e)
        => e.DragEffects = e.Data.Contains(DataFormats.Files) ? DragDropEffects.Copy : DragDropEffects.None;

    private void OnDrop(object? sender, DragEventArgs e)
    {
        if (DataContext is not ImportViewModel vm)
        {
            return;
        }

        var file = e.Data.GetFiles()?.FirstOrDefault();
        if (file?.TryGetLocalPath() is { } path)
        {
            vm.LoadFile(path);
        }
    }

    private async void OnBrowseClick(object? sender, RoutedEventArgs e)
    {
        var storage = TopLevel.GetTopLevel(this)?.StorageProvider;
        if (storage is null || DataContext is not ImportViewModel vm)
        {
            return;
        }

        var files = await storage.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = "Choose a questions file",
            AllowMultiple = false,
            FileTypeFilter = new[]
            {
                new FilePickerFileType("Questions file") { Patterns = new[] { "*.csv", "*.xlsx" } },
                new FilePickerFileType("CSV file") { Patterns = new[] { "*.csv" } },
                new FilePickerFileType("Excel workbook") { Patterns = new[] { "*.xlsx" } }
            }
        });

        if (files.Count > 0 && files[0].TryGetLocalPath() is { } path)
        {
            vm.LoadFile(path);
        }
    }
}
