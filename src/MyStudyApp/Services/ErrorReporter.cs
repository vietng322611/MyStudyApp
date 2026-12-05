namespace MyStudyApp.Services;

/// <summary>Cầu nối để lớp UI hiển thị lỗi phát sinh từ command mà không cần coupling.</summary>
public static class ErrorReporter
{
    /// <summary>Được App gán khi cửa sổ chính sẵn sàng.</summary>
    public static Action<Exception>? Handler { get; set; }

    public static void Report(Exception exception)
    {
        AppLog.Error("Unhandled command exception.", exception);

        var handler = Handler;
        if (handler is null)
        {
            return;
        }

        try
        {
            handler(exception);
        }
        catch
        {
            // Reporting must never throw.
        }
    }
}
