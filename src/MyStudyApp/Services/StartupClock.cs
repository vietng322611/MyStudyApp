using System.Diagnostics;

namespace MyStudyApp.Services;

/// <summary>
/// Đo các mốc khởi động của tiến trình. Chỉ ghi log, không ảnh hưởng hành vi;
/// dùng để biết pha nào chậm khi app mở.
/// </summary>
public static class StartupClock
{
    private static readonly Stopwatch Clock = Stopwatch.StartNew();

    public static long ElapsedMs => Clock.ElapsedMilliseconds;

    public static void Mark(string phase)
        => AppLog.Info($"startup +{Clock.ElapsedMilliseconds} ms: {phase}");
}
