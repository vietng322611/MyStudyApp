using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Markup.Xaml;
using MyStudyApp.Views;

namespace MyStudyApp.Dev.Views;

/// <summary>
/// Cửa sổ dev: đúng khung của app thật, thêm một thanh công cụ mỏng ở dưới để chuyển scene
/// và chạy walkthrough. Đây là project riêng cho dev; app sản phẩm không tham chiếu tới nó.
/// </summary>
public partial class DevWindow : Window
{
    private DevViewModel? _viewModel;

    public DevWindow()
    {
        InitializeComponent();

        // Panel scene được dùng làm gốc để tìm control theo x:Name.
        _viewModel = new DevViewModel(this.FindControl<ContentControl>("PageHost")!, this);
        DataContext = _viewModel;

        Closed += (_, _) =>
        {
            _viewModel?.Dispose();
            _viewModel = null;
        };

        Opened += (_, _) => _viewModel?.Drain();
    }

    private void InitializeComponent() => AvaloniaXamlLoader.Load(this);

    /// <summary>Phím tắt dùng chung đúng một bản logic với app thật.</summary>
    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (_viewModel is not null && ShellKeyRouter.Handle(_viewModel.Shell, e))
        {
            e.Handled = true;
            return;
        }

        base.OnKeyDown(e);
    }
}
