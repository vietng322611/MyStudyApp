using System.Runtime.InteropServices;

namespace MyStudyApp.Services;

/// <summary>Đọc thiết lập "reduce motion" của hệ thống để bật/tắt animation trang trí.</summary>
public static class MotionSettings
{
    private const uint SpiGetClientAreaAnimation = 0x1042;

    /// <summary>
    /// True khi nên chạy animation. Biến môi trường <c>MYSTUDY_REDUCE_MOTION=1</c> luôn thắng,
    /// hữu ích khi test mà không phải đổi thiết lập hệ thống.
    /// </summary>
    public static bool AnimationsEnabled { get; } = Resolve();

    private static bool Resolve()
    {
        if (Environment.GetEnvironmentVariable("MYSTUDY_REDUCE_MOTION") is { Length: > 0 } flag)
        {
            return !(flag == "1" || flag.Equals("true", StringComparison.OrdinalIgnoreCase));
        }

        if (!RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
        {
            return true;
        }

        try
        {
            return SystemParametersInfo(SpiGetClientAreaAnimation, 0, out var enabled, 0) && enabled;
        }
        catch
        {
            return true;
        }
    }

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool SystemParametersInfo(uint action, uint param, out bool value, uint winIni);
}
