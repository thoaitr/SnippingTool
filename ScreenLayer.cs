using System.Runtime.InteropServices;

namespace SnippingTool;

/// <summary>
/// Bản sao của ảnh ở dạng GDI. Vẽ lên màn hình nhanh hơn GDI+ nhiều,
/// nhờ vậy kéo vùng chọn trên hai màn hình lớn vẫn mượt.
/// </summary>
internal sealed class ScreenLayer : IDisposable
{
    private const uint SRCCOPY = 0x00CC0020;

    private readonly IntPtr _bitmap;
    private readonly IntPtr _dc;
    private readonly IntPtr _previous;

    public ScreenLayer(Bitmap image)
    {
        _bitmap = image.GetHbitmap();
        _dc = CreateCompatibleDC(IntPtr.Zero);
        _previous = SelectObject(_dc, _bitmap);
    }

    /// <summary>Vẽ một phần ảnh vào đúng vị trí đó. Không áp dụng vùng cắt (clip) của Graphics.</summary>
    public void Draw(Graphics g, Rectangle area)
    {
        if (area.Width <= 0 || area.Height <= 0)
            return;

        IntPtr target = g.GetHdc();
        try
        {
            BitBlt(target, area.X, area.Y, area.Width, area.Height, _dc, area.X, area.Y, SRCCOPY);
        }
        finally
        {
            g.ReleaseHdc(target);
        }
    }

    public void Dispose()
    {
        SelectObject(_dc, _previous);
        DeleteDC(_dc);
        DeleteObject(_bitmap);
    }

    [DllImport("gdi32.dll")]
    private static extern IntPtr CreateCompatibleDC(IntPtr hdc);

    [DllImport("gdi32.dll")]
    private static extern bool DeleteDC(IntPtr hdc);

    [DllImport("gdi32.dll")]
    private static extern IntPtr SelectObject(IntPtr hdc, IntPtr obj);

    [DllImport("gdi32.dll")]
    private static extern bool DeleteObject(IntPtr obj);

    [DllImport("gdi32.dll")]
    private static extern bool BitBlt(IntPtr target, int x, int y, int width, int height,
        IntPtr source, int sourceX, int sourceY, uint operation);
}
