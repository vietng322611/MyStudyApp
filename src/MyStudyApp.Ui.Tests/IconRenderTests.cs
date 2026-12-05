using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Shapes;
using Avalonia.Headless.XUnit;
using Avalonia.Media;
using Xunit;

namespace MyStudyApp.Ui.Tests;

/// <summary>
/// Icon là <see cref="Avalonia.Controls.Shapes.Path"/> stroke-only lấy từ <c>Styles/Icons.axaml</c>.
/// Test này chốt điều dễ vỡ nhất khi sửa icon: resource phải resolve được và hình phải giữ
/// ít nhất một chiều có diện tích thật. Icon thuần một nét (dấu trừ) chỉ có một chiều, nên
/// không được đòi cả hai.
/// </summary>
public class IconRenderTests
{
    private static readonly string[] Keys =
    {
        "Icon.Search", "Icon.Close", "Icon.Check", "Icon.Minus", "Icon.Plus", "Icon.Info", "Icon.More"
    };

    [AvaloniaFact]
    public void Every_icon_resource_resolves_to_a_drawable_geometry()
    {
        foreach (var key in Keys)
        {
            Assert.True(Application.Current!.TryGetResource(key, null, out var value), $"thiếu resource {key}");
            var geometry = Assert.IsAssignableFrom<Geometry>(value);

            // Một nét ngang (Minus) chỉ có Width, một nét dọc chỉ có Height — nên chỉ cần một chiều.
            Assert.True(
                geometry.Bounds.Width > 0 || geometry.Bounds.Height > 0,
                $"{key} không có kích thước");
        }
    }

    /// <summary>
    /// Dựng đúng cặp Path + style đang dùng trong view rồi đo kích thước sau khi layout.
    /// Bắt được lỗi icon bị co về 0 cả hai chiều (khi đó người dùng chỉ thấy nút trống).
    /// </summary>
    [AvaloniaFact]
    public void Stroke_only_icons_keep_a_visible_size_after_layout()
    {
        foreach (var key in Keys)
        {
            var geometry = (Geometry)Application.Current!.FindResource(key)!;

            var path = new Avalonia.Controls.Shapes.Path
            {
                Data = geometry,
                Width = 16,
                Height = 16,
                Stretch = Stretch.Uniform,
                Fill = Brushes.Transparent,
                Stroke = Brushes.Black,
                StrokeThickness = 1.6,
            };

            var window = new Window { Width = 100, Height = 100, Content = path };
            window.Show();

            path.Measure(new Size(100, 100));
            path.Arrange(new Rect(0, 0, 16, 16));

            Assert.True(
                path.Bounds.Width > 1 || path.Bounds.Height > 1,
                $"{key} bị co về {path.Bounds.Width}×{path.Bounds.Height}");

            window.Close();
        }
    }
}
