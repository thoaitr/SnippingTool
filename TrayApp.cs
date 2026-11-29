using System.Diagnostics;
using Microsoft.Win32;

namespace SnippingTool;

/// <summary>App chạy nền: biểu tượng ở khay hệ thống và phím tắt chụp.</summary>
internal sealed class TrayApp : ApplicationContext
{
    private readonly NotifyIcon _tray;
    private readonly ContextMenuStrip _menu = new();
    private readonly ToolStripMenuItem _captureItem;
    private readonly HotkeyManager _hotkeys = new();
    private readonly System.Windows.Forms.Timer _delay = new() { Interval = 250 };
    private readonly RegisteredWaitHandle _exitWait;
    private Icon _icon;
    private bool _quiet;
    private CaptureOverlay? _overlay;

    /// <param name="exitRequest">Bộ cài bật tín hiệu này để báo app tự đóng.</param>
    /// <param name="quietStart">Không hiện thông báo phím tắt khi app tự mở cùng Windows.</param>
    public TrayApp(EventWaitHandle exitRequest, bool quietStart = false)
    {
        _quiet = quietStart;

        _menu.Items.Add(new ToolStripMenuItem($"{AppInfo.Name} {AppInfo.Version}") { Enabled = false });
        _menu.Items.Add(new ToolStripSeparator());
        _captureItem = new ToolStripMenuItem("Chụp màn hình", null, (_, _) => _delay.Start());
        _menu.Items.Add(_captureItem);
        _menu.Items.Add(new ToolStripSeparator());
        if (AppInfo.FindUninstaller() is { } uninstaller)
            _menu.Items.Add("Gỡ cài đặt...", null, (_, _) => StartUninstall(uninstaller));
        _menu.Items.Add("Thoát", null, (_, _) => ExitThread());

        _icon = LoadIcon();
        _tray = new NotifyIcon
        {
            Icon = _icon,
            Text = AppInfo.Name,
            ContextMenuStrip = _menu,
            Visible = true,
        };
        _tray.DoubleClick += (_, _) => _delay.Start();

        // Đợi menu đóng hẳn rồi mới chụp, để menu không lọt vào ảnh.
        _delay.Tick += (_, _) =>
        {
            _delay.Stop();
            StartCapture();
        };

        SystemEvents.DisplaySettingsChanged += OnDisplayChanged;

        // Tín hiệu đến từ luồng khác, nên chuyển về luồng giao diện rồi mới đóng app.
        var ui = SynchronizationContext.Current!;
        _exitWait = ThreadPool.RegisterWaitForSingleObject(exitRequest,
            (_, _) => ui.Post(_ => ExitThread(), null), null, Timeout.Infinite, executeOnlyOnce: true);

        _hotkeys.Pressed += StartCapture;
        _hotkeys.Changed += OnHotkeyChanged;
        _hotkeys.Start();
    }

    private void OnHotkeyChanged()
    {
        var current = _hotkeys.Current;
        string preferred = HotkeyManager.Preferred.Name;

        _captureItem.Text = current is null ? "Chụp màn hình" : $"Chụp màn hình ({current.Name})";
        _tray.Text = current is null ? AppInfo.Name : $"{AppInfo.Name} - {current.Name}";

        if (current is null)
            Notify($"{preferred} và các phím dự phòng đều đang bị app khác dùng. Hãy bấm đúp vào biểu tượng này để chụp.", ToolTipIcon.Warning);
        else if (current != HotkeyManager.Preferred)
            Notify($"{preferred} đang bị app khác dùng, nên tạm thời hãy bấm {current.Name}. App sẽ tự chuyển về {preferred} khi phím này trống.", ToolTipIcon.Warning);
        else if (!_quiet)
            Notify($"Bấm {current.Name} để chụp màn hình.", ToolTipIcon.Info);

        _quiet = false;
    }

    private void StartCapture()
    {
        if (_overlay is not null)
            return;

        ScreenSnapshot? snapshot = null;
        try
        {
            snapshot = ScreenSnapshot.Take();
            _overlay = new CaptureOverlay(snapshot);
        }
        catch (Exception ex)
        {
            snapshot?.Dispose();
            Notify($"Không chụp được màn hình: {ex.Message}", ToolTipIcon.Error);
            return;
        }

        _overlay.Notice += text => Notify(text, ToolTipIcon.Info);
        _overlay.FormClosed += (_, _) => _overlay = null;
        _overlay.Show();
    }

    private void Notify(string text, ToolTipIcon icon) =>
        _tray.ShowBalloonTip(4000, AppInfo.Name, text, icon);

    /// <summary>Lấy biểu tượng đúng cỡ của màn hình chính, để luôn nét.</summary>
    private static Icon LoadIcon()
    {
        var screen = Screen.PrimaryScreen?.Bounds ?? Rectangle.Empty;
        float scale = Native.GetScaleAt(new Point(screen.X + screen.Width / 2, screen.Y + screen.Height / 2));
        int size = (int)Math.Round(16 * scale);

        using var stream = typeof(TrayApp).Assembly.GetManifestResourceStream("SnippingTool.ico")!;
        return new Icon(stream, size, size);
    }

    private void OnDisplayChanged(object? sender, EventArgs e)
    {
        var old = _icon;
        _icon = LoadIcon();
        _tray.Icon = _icon;
        old.Dispose();
    }

    /// <summary>Mở chương trình gỡ cài đặt. Chương trình này sẽ hỏi lại rồi tự đóng app.</summary>
    private void StartUninstall(string uninstaller)
    {
        try
        {
            // Không chạy trong thư mục của app, nếu không Windows sẽ không cho xóa thư mục đó.
            using var process = Process.Start(new ProcessStartInfo(uninstaller)
            {
                UseShellExecute = true,
                WorkingDirectory = Path.GetTempPath(),
            });
        }
        catch (Exception ex)
        {
            Notify($"Không mở được chương trình gỡ cài đặt: {ex.Message}", ToolTipIcon.Error);
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            SystemEvents.DisplaySettingsChanged -= OnDisplayChanged;
            _exitWait.Unregister(null);
            _overlay?.Close();
            _hotkeys.Dispose();
            _delay.Dispose();
            _tray.Visible = false;
            _tray.Dispose();
            _menu.Dispose();
            _icon.Dispose();
        }
        base.Dispose(disposing);
    }
}
