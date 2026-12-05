using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Threading;
using Avalonia.VisualTree;
using MyStudyApp.Services;

namespace MyStudyApp.Automation;

/// <summary>
/// Driver UI dùng chung cho test E2E và cửa sổ dev: dựng cửa sổ thật + ViewModel thật trên
/// một DB tạm, rồi cho phép bấm control theo x:Name giống người dùng thật.
/// Chỉ dùng cho dev/test — không có đường nào từ MyStudyApp trỏ tới project này.
/// </summary>
public sealed class SceneDriver : IDisposable
{
    private readonly List<string> _log = new();
    private readonly string? _ownedDatabasePath;
    private readonly Control _root;
    private readonly Window _keyTarget;

    private SceneDriver(
        AppServices services,
        ViewModels.MainWindowViewModel shell,
        Control root,
        Window keyTarget,
        string? ownedDatabasePath)
    {
        Services = services;
        Shell = shell;
        _root = root;
        _keyTarget = keyTarget;
        _ownedDatabasePath = ownedDatabasePath;
    }

    public AppServices Services { get; }

    public ViewModels.MainWindowViewModel Shell { get; }

    /// <summary>Cây visual đang được điều khiển (cửa sổ thật, hoặc panel của cửa sổ dev).</summary>
    public Control Root => _root;

    /// <summary>Nhật ký thao tác, dùng để hiển thị trong cửa sổ dev và khi test fail.</summary>
    public IReadOnlyList<string> Log => _log;

    /// <summary>
    /// Test E2E: dựng cửa sổ thật trên một DB tạm, tự đóng và xoá DB khi Dispose.
    /// Phải gọi khi Avalonia đã khởi tạo.
    /// </summary>
    /// <param name="seed">Tạo dữ liệu mẫu trước khi mở cửa sổ.</param>
    public static SceneDriver Boot(Action<AppServices>? seed = null)
    {
        var databasePath = Path.Combine(Path.GetTempPath(), "MyStudyApp.Automation", $"{Guid.NewGuid():N}.db");
        var services = AppServices.Create(databasePath);
        seed?.Invoke(services);

        var shell = new ViewModels.MainWindowViewModel(services);
        var window = new Views.MainWindow { DataContext = shell };
        window.Show();

        var driver = new SceneDriver(services, shell, window, window, databasePath);
        driver.Drain();
        return driver;
    }

    /// <summary>
    /// cửa sổ dev: gắn driver vào một panel đã có sẵn trong cửa sổ dev.
    /// Không sở hữu cửa sổ, không tự xoá DB.
    /// </summary>
    public static SceneDriver Attach(AppServices services, ViewModels.MainWindowViewModel shell, Control root, Window keyTarget)
    {
        var driver = new SceneDriver(services, shell, root, keyTarget, null);
        driver.Drain();
        return driver;
    }

    /// <summary>Tìm control theo x:Name; ném lỗi nếu không thấy.</summary>
    public T Find<T>(string name) where T : Control
        => TryFind<T>(name) ?? throw new InvalidOperationException($"Không tìm thấy control '{name}' ({typeof(T).Name}).");

    /// <summary>Tìm control theo x:Name, trả null nếu không thấy.</summary>
    public T? TryFind<T>(string name) where T : Control
        => _root.GetVisualDescendants().OfType<T>().FirstOrDefault(c => c.Name == name);

    /// <summary>Bấm Button theo x:Name.</summary>
    public void Click(string name)
    {
        var button = Find<Button>(name);
        if (!button.IsEffectivelyEnabled)
        {
            throw new InvalidOperationException($"Button '{name}' đang bị vô hiệu hoá.");
        }

        button.Command?.Execute(button.CommandParameter);
        Drain();
        Record($"click {name}");
    }

    /// <summary>Bấm Button theo label hiển thị (cho button không có x:Name). Trả false nếu không có.</summary>
    public bool ClickByContent(string content)
    {
        var button = _root.GetVisualDescendants()
            .OfType<Button>()
            .FirstOrDefault(b => b.IsEffectivelyVisible && string.Equals(b.Content as string, content, StringComparison.Ordinal));

        if (button is null)
        {
            return false;
        }

        button.Command?.Execute(button.CommandParameter);
        Drain();
        Record($"click '{content}'");
        return true;
    }

    /// <summary>Có Button hiển thị với label này không.</summary>
    public bool HasButton(string content)
        => _root.GetVisualDescendants()
            .OfType<Button>()
            .Any(b => b.IsEffectivelyVisible && string.Equals(b.Content as string, content, StringComparison.Ordinal));

    /// <summary>Gõ text vào TextBox theo x:Name.</summary>
    public void Type(string name, string text)
    {
        var box = Find<TextBox>(name);
        box.Text = text;
        box.CaretIndex = text.Length;
        Drain();
        Record($"type {name} = '{text}'");
    }

    /// <summary>Đọc text hiện tại của một TextBox.</summary>
    public string ReadText(string name) => Find<TextBox>(name).Text ?? string.Empty;

    /// <summary>Gửi một phím tới cửa sổ, đi đúng tuyến OnKeyDown như người dùng bấm.</summary>
    public void SendKey(Key key, KeyModifiers modifiers = KeyModifiers.None)
    {
        _keyTarget.RaiseEvent(new KeyEventArgs
        {
            RoutedEvent = InputElement.KeyDownEvent,
            Key = key,
            KeyModifiers = modifiers,
            Source = _keyTarget
        });
        Drain();
        Record(modifiers == KeyModifiers.None ? $"key {key}" : $"key {modifiers}+{key}");
    }

    /// <summary>Chạy hết hàng đợi UI (binding + layout) để trạng thái ổn định trước khi assert.</summary>
    public void Drain()
    {
        Dispatcher.UIThread.RunJobs();
        _root.UpdateLayout();
        Dispatcher.UIThread.RunJobs();
    }

    /// <summary>Có phải driver sở hữu cửa sổ (chế độ test) hay chỉ gắn vào panel (chế độ cửa sổ dev).</summary>
    public bool OwnsWindow => _ownedDatabasePath is not null;

    public void Dispose()
    {
        if (_root is Window window)
        {
            try
            {
                window.Close();
            }
            catch (InvalidOperationException)
            {
                // Teardown headless: bỏ qua lỗi đóng cửa sổ.
            }
        }

        if (_ownedDatabasePath is null)
        {
            return;
        }

        Services.Dispose();
        Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();

        try
        {
            if (File.Exists(_ownedDatabasePath))
            {
                File.Delete(_ownedDatabasePath);
            }
        }
        catch (IOException)
        {
            // File tạm còn bị giữ: để hệ điều hành dọn.
        }
    }

    private void Record(string entry) => _log.Add(entry);
}
