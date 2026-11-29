using System.Drawing.Drawing2D;

namespace SnippingTool;

/// <summary>Màu sắc, phông chữ và hình khối dùng chung.</summary>
internal static class Theme
{
    public static readonly Color Accent = Color.FromArgb(10, 124, 255);
    public static readonly Color Panel = Color.FromArgb(240, 36, 37, 41);
    public static readonly Color ButtonHover = Color.FromArgb(70, 72, 79);
    public static readonly Color ButtonActive = Color.FromArgb(22, 62, 112);
    public static readonly Color ActiveIcon = Color.FromArgb(96, 174, 255);
    public static readonly Color Icon = Color.White;
    public static readonly Color DisabledIcon = Color.FromArgb(110, 112, 118);
    public static readonly Color Done = Color.FromArgb(62, 207, 98);

    /// <summary>Các màu để vẽ. Tên màu hiện ra khi rê chuột vào ô màu.</summary>
    public static readonly (string Name, Color Color)[] Palette =
    [
        ("Đỏ", Color.FromArgb(239, 45, 45)),
        ("Cam", Color.FromArgb(255, 138, 0)),
        ("Vàng", Color.FromArgb(255, 214, 10)),
        ("Xanh lá", Color.FromArgb(40, 185, 85)),
        ("Xanh ngọc", Color.FromArgb(0, 188, 212)),
        ("Xanh dương", Color.FromArgb(10, 124, 255)),
        ("Tím", Color.FromArgb(155, 81, 224)),
        ("Đen", Color.FromArgb(20, 20, 20)),
        ("Trắng", Color.White),
    ];

    /// <summary>Phông chữ của app, gồm cả chữ viết lên ảnh.</summary>
    private const string DefaultFont = "Arial";

    private static readonly Dictionary<(string Family, float Size, FontStyle Style), Font> Fonts = [];

    /// <summary>Lấy phông chữ theo pixel. Phông được dùng lại nên không được Dispose.</summary>
    public static Font GetFont(float pixels, FontStyle style = FontStyle.Regular, string family = DefaultFont)
    {
        var key = (family, pixels, style);
        if (!Fonts.TryGetValue(key, out var font))
            Fonts[key] = font = new Font(family, pixels, style, GraphicsUnit.Pixel);
        return font;
    }

    /// <summary>Màu chữ hoặc màu nền dễ nhìn khi đặt cạnh màu đã cho.</summary>
    public static Color ContrastOf(Color color)
    {
        double brightness = (0.299 * color.R + 0.587 * color.G + 0.114 * color.B) / 255;
        return brightness > 0.6 ? Color.FromArgb(30, 30, 30) : Color.White;
    }

    public static GraphicsPath RoundedRect(Rectangle r, int radius)
    {
        int d = Math.Max(1, Math.Min(radius * 2, Math.Min(r.Width, r.Height)));
        var path = new GraphicsPath();
        path.AddArc(r.X, r.Y, d, d, 180, 90);
        path.AddArc(r.Right - d, r.Y, d, d, 270, 90);
        path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
        path.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
        path.CloseFigure();
        return path;
    }
}
