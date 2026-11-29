using System.Drawing.Drawing2D;
using System.Drawing.Text;

namespace SnippingTool;

/// <summary>Vẽ biểu tượng trên các nút của thanh công cụ.</summary>
internal static class Icons
{
    // Phông biểu tượng có sẵn: Fluent trên Windows 11, MDL2 trên Windows 10.
    private static readonly string GlyphFamily = FindGlyphFamily();

    private static readonly Dictionary<string, string> Glyphs = new()
    {
        ["cancel"] = "",
        ["pin"] = "",
        ["save"] = "",
        ["copy"] = "",
        ["done"] = "",
        ["undo"] = "",
        ["pen"] = "",
        ["highlighter"] = "",
    };

    private static readonly StringFormat Centered = new(StringFormat.GenericTypographic)
    {
        Alignment = StringAlignment.Center,
        LineAlignment = StringAlignment.Center,
        FormatFlags = StringFormatFlags.NoWrap | StringFormatFlags.NoClip,
    };

    public static void Draw(Graphics g, string id, Rectangle box, Color color, float scale)
    {
        var state = g.Save();
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = TextRenderingHint.AntiAlias;

        using var brush = new SolidBrush(color);
        using var pen = new Pen(color, 1.8f * scale)
        {
            StartCap = LineCap.Round,
            EndCap = LineCap.Round,
            LineJoin = LineJoin.Round,
        };

        if (Glyphs.TryGetValue(id, out var glyph))
            g.DrawString(glyph, Theme.GetFont(box.Height, FontStyle.Regular, GlyphFamily), brush, Center(box), Centered);
        else
            DrawShape(g, id, box, pen, brush);

        g.Restore(state);
    }

    private static void DrawShape(Graphics g, string id, RectangleF b, Pen pen, Brush brush)
    {
        // Đổi toạ độ 0..1 thành vị trí thật trong ô biểu tượng.
        PointF P(float x, float y) => new(b.X + b.Width * x, b.Y + b.Height * y);

        switch (id)
        {
            case "text":
                g.DrawString("T", Theme.GetFont(b.Height * 1.3f), brush, P(0.5f, 0.5f), Centered);
                break;

            case "rect":
                g.DrawRectangle(pen, b.X + b.Width * 0.08f, b.Y + b.Height * 0.08f, b.Width * 0.84f, b.Height * 0.84f);
                break;

            case "ellipse":
                g.DrawEllipse(pen, b.X + b.Width * 0.04f, b.Y + b.Height * 0.12f, b.Width * 0.92f, b.Height * 0.76f);
                break;

            case "line":
                g.DrawLine(pen, P(0.1f, 0.9f), P(0.9f, 0.1f));
                break;

            case "arrow":
                g.DrawLine(pen, P(0.1f, 0.9f), P(0.9f, 0.1f));
                g.DrawLines(pen, [P(0.4f, 0.1f), P(0.9f, 0.1f), P(0.9f, 0.6f)]);
                break;

            case "number":
                g.DrawEllipse(pen, b.X, b.Y, b.Width, b.Height);
                g.DrawString("1", Theme.GetFont(b.Height * 0.68f, FontStyle.Bold), brush, P(0.5f, 0.5f), Centered);
                break;

            case "mosaic":
                // Lưới chấm tròn, càng xa tâm chấm càng nhỏ.
                for (int row = 0; row < 5; row++)
                {
                    for (int col = 0; col < 5; col++)
                    {
                        float distance = MathF.Sqrt((row - 2) * (row - 2) + (col - 2) * (col - 2));
                        float r = b.Width * Math.Max(0.035f, 0.105f - distance * 0.025f);
                        var c = P(0.1f + col * 0.2f, 0.1f + row * 0.2f);
                        g.FillEllipse(brush, c.X - r, c.Y - r, r * 2, r * 2);
                    }
                }
                break;

            case "ocr":
                g.DrawLines(pen, [P(0, 0.28f), P(0, 0), P(0.28f, 0)]);
                g.DrawLines(pen, [P(0.72f, 0), P(1, 0), P(1, 0.28f)]);
                g.DrawLines(pen, [P(1, 0.72f), P(1, 1), P(0.72f, 1)]);
                g.DrawLines(pen, [P(0.28f, 1), P(0, 1), P(0, 0.72f)]);
                g.DrawString("A", Theme.GetFont(b.Height * 0.72f, FontStyle.Bold), brush, P(0.5f, 0.5f), Centered);
                break;

            case "free":
                g.DrawClosedCurve(pen, [P(0.1f, 0.4f), P(0.45f, 0.05f), P(0.92f, 0.25f), P(0.75f, 0.6f), P(0.85f, 0.92f), P(0.3f, 0.88f)]);
                break;

            case "window":
                g.DrawRectangle(pen, b.X, b.Y + b.Height * 0.1f, b.Width, b.Height * 0.8f);
                g.DrawLine(pen, P(0, 0.34f), P(1, 0.34f));
                break;

            case "full":
                g.DrawRectangle(pen, b.X, b.Y + b.Height * 0.05f, b.Width, b.Height * 0.68f);
                g.DrawLine(pen, P(0.5f, 0.73f), P(0.5f, 0.95f));
                g.DrawLine(pen, P(0.28f, 0.95f), P(0.72f, 0.95f));
                break;
        }
    }

    private static PointF Center(Rectangle r) => new(r.X + r.Width / 2f, r.Y + r.Height / 2f);

    private static string FindGlyphFamily()
    {
        using var fonts = new InstalledFontCollection();
        return fonts.Families.Any(f => f.Name == "Segoe Fluent Icons") ? "Segoe Fluent Icons" : "Segoe MDL2 Assets";
    }
}
