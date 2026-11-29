using System.Drawing.Imaging;
using System.Runtime.InteropServices;

namespace SnippingTool;

/// <summary>Một màn hình. Toạ độ tính từ góc trên bên trái của ảnh chụp.</summary>
internal sealed record MonitorArea(Rectangle Bounds, float Scale);

/// <summary>
/// Ảnh "đóng băng" của tất cả màn hình tại lúc bấm phím tắt,
/// kèm vị trí các màn hình và cửa sổ. Mọi toạ độ đều tính theo ảnh.
/// </summary>
internal sealed class ScreenSnapshot : IDisposable
{
    public required Point Origin { get; init; }
    public required Bitmap Image { get; init; }
    public required IReadOnlyList<MonitorArea> Monitors { get; init; }

    /// <summary>Các cửa sổ đang hiện, cửa sổ nằm trên cùng đứng đầu danh sách.</summary>
    public required IReadOnlyList<Rectangle> Windows { get; init; }

    public static ScreenSnapshot Take()
    {
        var area = SystemInformation.VirtualScreen;
        var windows = FindWindows(area);

        var image = new Bitmap(area.Width, area.Height, PixelFormat.Format32bppPArgb);
        try
        {
            using var g = Graphics.FromImage(image);
            g.CopyFromScreen(area.Location, Point.Empty, area.Size);
        }
        catch
        {
            image.Dispose();
            throw;
        }

        var monitors = Screen.AllScreens.Select(screen =>
        {
            var center = new Point(
                screen.Bounds.X + screen.Bounds.Width / 2,
                screen.Bounds.Y + screen.Bounds.Height / 2);
            var bounds = screen.Bounds;
            bounds.Offset(-area.X, -area.Y);
            return new MonitorArea(bounds, Native.GetScaleAt(center));
        }).ToList();

        return new ScreenSnapshot
        {
            Origin = area.Location,
            Image = image,
            Monitors = monitors,
            Windows = windows,
        };
    }

    private static List<Rectangle> FindWindows(Rectangle area)
    {
        var result = new List<Rectangle>();

        Native.EnumWindows((hWnd, _) =>
        {
            if (!Native.IsWindowVisible(hWnd) || Native.IsIconic(hWnd))
                return true;

            // Bỏ qua cửa sổ bị Windows ẩn (ví dụ ở desktop ảo khác).
            if (Native.DwmGetWindowAttribute(hWnd, Native.DWMWA_CLOAKED, out int cloaked, sizeof(int)) == 0 && cloaked != 0)
                return true;

            // Bỏ qua lớp phủ trong suốt mà chuột bấm xuyên qua được.
            long exStyle = Native.GetWindowLongPtr(hWnd, Native.GWL_EXSTYLE).ToInt64();
            if ((exStyle & Native.WS_EX_TRANSPARENT) != 0)
                return true;

            // Bỏ qua hình nền desktop.
            if (Native.GetClassName(hWnd) is "Progman" or "WorkerW")
                return true;

            // Dùng khung thật của cửa sổ, không tính phần bóng đổ xung quanh.
            if (Native.DwmGetWindowAttribute(hWnd, Native.DWMWA_EXTENDED_FRAME_BOUNDS,
                    out Native.RECT rect, Marshal.SizeOf<Native.RECT>()) != 0)
                return true;

            var bounds = Rectangle.Intersect(rect.ToRectangle(), area);
            if (bounds.Width < 20 || bounds.Height < 20)
                return true;

            bounds.Offset(-area.X, -area.Y);
            result.Add(bounds);
            return true;
        }, IntPtr.Zero);

        return result;
    }

    public void Dispose() => Image.Dispose();
}
