namespace SnippingTool;

internal static class Program
{
    [STAThread]
    private static void Main(string[] args)
    {
        ApplicationConfiguration.Initialize();
        bool autoStart = args.Contains(AppInfo.AutoStartArgument);

        // Tạo tín hiệu đóng app trước mutex. Nhờ vậy, khi bộ cài thấy app đang chạy thì luôn báo
        // được cho app, kể cả lúc app vừa mở.
        using var exitRequest = new EventWaitHandle(false, EventResetMode.AutoReset, AppInfo.ExitEventName);

        // Chỉ cho chạy một bản, để hai bản không tranh nhau phím tắt.
        using var mutex = new Mutex(true, AppInfo.MutexName, out bool isFirst);
        if (!isFirst)
        {
            // Windows tự mở app lúc đăng nhập, trong khi người dùng đã mở trước rồi.
            if (autoStart)
                return;

            // Bản thứ hai chỉ hiện thông báo. Nó bỏ mutex để không bị tính là app đang chạy,
            // và tự đóng khi bộ cài báo, vì file .exe của nó cũng đang được dùng.
            mutex.Dispose();
            ThreadPool.RegisterWaitForSingleObject(exitRequest,
                (_, _) => Environment.Exit(0), null, Timeout.Infinite, executeOnlyOnce: true);

            MessageBox.Show(
                $"{AppInfo.Name} đang chạy rồi. Hãy tìm biểu tượng của app ở khay hệ thống, cạnh đồng hồ.",
                AppInfo.Name, MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        using var app = new TrayApp(exitRequest, quietStart: autoStart);
        Application.Run(app);
    }
}
