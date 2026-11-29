namespace SnippingTool;

internal sealed record Hotkey(string Name, uint Modifiers, Keys Key);

/// <summary>
/// Đăng ký phím tắt chụp. Nếu phím chính đang bị app khác dùng thì tạm dùng
/// phím dự phòng, và cứ 5 giây thử lại để chuyển về phím chính khi nó trống.
/// </summary>
internal sealed class HotkeyManager : NativeWindow, IDisposable
{
    /// <summary>Phím đầu tiên là phím chính, các phím sau là dự phòng.</summary>
    public static readonly Hotkey[] Candidates =
    [
        new("Ctrl+Alt+S", Native.MOD_CONTROL | Native.MOD_ALT, Keys.S),
        new("Ctrl+Alt+D", Native.MOD_CONTROL | Native.MOD_ALT, Keys.D),
        new("Ctrl+Alt+Q", Native.MOD_CONTROL | Native.MOD_ALT, Keys.Q),
    ];

    private readonly System.Windows.Forms.Timer _retry = new() { Interval = 5000 };
    private int _current = -1;

    public event Action? Pressed;
    public event Action? Changed;

    public static Hotkey Preferred => Candidates[0];
    public Hotkey? Current => _current >= 0 ? Candidates[_current] : null;

    public void Start()
    {
        CreateHandle(new CreateParams { Parent = Native.HWND_MESSAGE });
        _retry.Tick += (_, _) => TryRegister();
        TryRegister();
        if (_current < 0)
            Changed?.Invoke();
    }

    private void TryRegister()
    {
        // Chưa có phím nào thì thử tất cả. Đang dùng phím dự phòng thì chỉ thử lại phím chính.
        int count = _current < 0 ? Candidates.Length : 1;
        for (int i = 0; i < count && _current != 0; i++)
        {
            var key = Candidates[i];
            if (!Native.RegisterHotKey(Handle, i + 1, key.Modifiers | Native.MOD_NOREPEAT, (uint)key.Key))
                continue;

            if (_current >= 0)
                Native.UnregisterHotKey(Handle, _current + 1);

            _current = i;
            Changed?.Invoke();
            break;
        }

        _retry.Enabled = _current != 0;
    }

    protected override void WndProc(ref Message m)
    {
        if (m.Msg == Native.WM_HOTKEY)
        {
            Pressed?.Invoke();
            return;
        }
        base.WndProc(ref m);
    }

    public void Dispose()
    {
        _retry.Dispose();
        if (Handle == IntPtr.Zero)
            return;
        if (_current >= 0)
            Native.UnregisterHotKey(Handle, _current + 1);
        DestroyHandle();
    }
}
