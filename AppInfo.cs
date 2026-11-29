namespace SnippingTool;

/// <summary>Tên, phiên bản và các mã nhận dạng dùng chung của app.</summary>
internal static class AppInfo
{
    public const string Name = "Snipping Tool";

    // Bộ cài (installer\SnippingTool.iss) dùng đúng hai tên này để biết app đang chạy
    // và báo app tự đóng. Không đổi, nếu không bản cài mới sẽ không đóng được bản cũ.
    public const string MutexName = @"Local\SnippingToolApp.Running.7C1B6E52";
    public const string ExitEventName = @"Local\SnippingToolApp.Exit.7C1B6E52";

    /// <summary>Windows mở app lúc đăng nhập bằng tham số này, để không hiện thông báo mỗi ngày.</summary>
    public const string AutoStartArgument = "--autostart";

    /// <summary>Ví dụ "v01", giống tên file cài SnippingTool_v01.exe.</summary>
    public static string Version { get; } =
        $"v{typeof(AppInfo).Assembly.GetName().Version?.Major ?? 0:00}";

    /// <summary>Chương trình gỡ cài đặt nằm cạnh app, hoặc null nếu app không được cài bằng bộ cài.</summary>
    public static string? FindUninstaller() =>
        Directory.EnumerateFiles(AppContext.BaseDirectory, "unins*.exe").Order().FirstOrDefault();
}
