using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

namespace SnippingTool;

internal enum Tool { None, Text, Pen, Highlighter, Rect, Arrow, Ellipse, Line, Number, Mosaic }

/// <summary>Một nét vẽ hoặc ghi chú trên ảnh. Toạ độ tính theo ảnh chụp toàn màn hình.</summary>
internal abstract class Annotation
{
    /// <summary>Vùng cần vẽ lại khi ghi chú này thay đổi.</summary>
    public abstract Rectangle Bounds { get; }

    /// <summary>Đúng khi người dùng chỉ bấm mà chưa kéo, nên không cần giữ lại.</summary>
    public virtual bool IsEmpty => false;

    public virtual void DragTo(Point p) { }

    public abstract void Draw(Graphics g);

    protected static Rectangle FromPoints(Point a, Point b) => Rectangle.FromLTRB(
        Math.Min(a.X, b.X), Math.Min(a.Y, b.Y), Math.Max(a.X, b.X), Math.Max(a.Y, b.Y));
}

/// <summary>Nét bút vẽ tự do. Bút dạ quang dùng nét to và màu trong suốt.</summary>
internal sealed class StrokeAnnotation(Point start, Color color, float width) : Annotation
{
    private readonly List<Point> _points = [start];
    private Rectangle _area = new(start, new Size(1, 1));

    public override Rectangle Bounds
    {
        get
        {
            int margin = (int)width + 4;
            return Rectangle.Inflate(_area, margin, margin);
        }
    }

    public override void DragTo(Point p)
    {
        if (p == _points[^1])
            return;
        _points.Add(p);
        _area = Rectangle.Union(_area, new Rectangle(p, new Size(1, 1)));
    }

    public override void Draw(Graphics g)
    {
        if (_points.Count == 1)
        {
            using var brush = new SolidBrush(color);
            g.FillEllipse(brush, _points[0].X - width / 2, _points[0].Y - width / 2, width, width);
            return;
        }

        using var pen = new Pen(color, width)
        {
            StartCap = LineCap.Round,
            EndCap = LineCap.Round,
            LineJoin = LineJoin.Round,
        };
        g.DrawLines(pen, _points.ToArray());
    }
}

/// <summary>Khung chữ nhật, elip, đường thẳng hoặc mũi tên.</summary>
internal sealed class ShapeAnnotation(Tool kind, Point start, Color color, float width) : Annotation
{
    private readonly Point _start = start;
    private Point _end = start;

    private float HeadLength => Math.Max(14f, width * 4.5f);

    public override Rectangle Bounds
    {
        get
        {
            int margin = (int)(HeadLength + width) + 4;
            return Rectangle.Inflate(FromPoints(_start, _end), margin, margin);
        }
    }

    public override bool IsEmpty => Math.Abs(_end.X - _start.X) < 3 && Math.Abs(_end.Y - _start.Y) < 3;

    public override void DragTo(Point p) => _end = p;

    public override void Draw(Graphics g)
    {
        if (IsEmpty)
            return;

        using var pen = new Pen(color, width)
        {
            StartCap = LineCap.Round,
            EndCap = LineCap.Round,
            LineJoin = LineJoin.Round,
        };
        var box = FromPoints(_start, _end);

        switch (kind)
        {
            case Tool.Rect:
                g.DrawRectangle(pen, box);
                break;
            case Tool.Ellipse:
                g.DrawEllipse(pen, box);
                break;
            case Tool.Line:
                g.DrawLine(pen, _start, _end);
                break;
            case Tool.Arrow:
                DrawArrow(g, pen);
                break;
        }
    }

    private void DrawArrow(Graphics g, Pen pen)
    {
        float dx = _end.X - _start.X, dy = _end.Y - _start.Y;
        float length = MathF.Sqrt(dx * dx + dy * dy);
        float ux = dx / length, uy = dy / length;
        float head = Math.Min(HeadLength, length);
        float half = head * 0.5f;

        // Thân dừng ở đáy đầu mũi tên để phần mũi luôn nhọn.
        var neck = new PointF(_end.X - ux * head, _end.Y - uy * head);
        if (length > head)
            g.DrawLine(pen, _start, new PointF(neck.X + ux, neck.Y + uy));

        using var brush = new SolidBrush(pen.Color);
        g.FillPolygon(brush,
        [
            new PointF(_end.X, _end.Y),
            new PointF(neck.X - uy * half, neck.Y + ux * half),
            new PointF(neck.X + uy * half, neck.Y - ux * half),
        ]);
    }
}

/// <summary>Số thứ tự trong hình tròn: 1, 2, 3...</summary>
internal sealed class NumberAnnotation(Point center, int number, Color color, float radius) : Annotation
{
    private static readonly StringFormat Centered = new(StringFormat.GenericTypographic)
    {
        Alignment = StringAlignment.Center,
        LineAlignment = StringAlignment.Center,
        FormatFlags = StringFormatFlags.NoWrap | StringFormatFlags.NoClip,
    };

    public override Rectangle Bounds
    {
        get
        {
            int r = (int)radius + 4;
            return new Rectangle(center.X - r, center.Y - r, r * 2, r * 2);
        }
    }

    public override void Draw(Graphics g)
    {
        var contrast = Theme.ContrastOf(color);
        var circle = new RectangleF(center.X - radius, center.Y - radius, radius * 2, radius * 2);

        using var fill = new SolidBrush(color);
        using var border = new Pen(contrast, Math.Max(1.5f, radius * 0.1f));
        using var text = new SolidBrush(contrast);
        g.FillEllipse(fill, circle);
        g.DrawEllipse(border, circle);

        // Số có từ 2 chữ số trở lên thì thu nhỏ để vừa hình tròn.
        float size = radius * (number < 10 ? 1.25f : number < 100 ? 1.0f : 0.75f);
        g.DrawString(number.ToString(), Theme.GetFont(size, FontStyle.Bold), text, new PointF(center.X, center.Y), Centered);
    }
}

/// <summary>Chữ viết lên ảnh. Các dòng đã được ngắt sẵn, đúng như lúc gõ.</summary>
internal sealed class TextAnnotation(
    Point location, string[] lines, int lineHeight, Color color, float size) : Annotation
{
    public override Rectangle Bounds
    {
        get
        {
            int width = lines.Max(line => TextRenderer.MeasureText(line, Theme.GetFont(size)).Width);
            var area = new Rectangle(location, new Size(width, lineHeight * lines.Length));
            return Rectangle.Inflate(area, (int)size, (int)size);
        }
    }

    public override void Draw(Graphics g)
    {
        using var brush = new SolidBrush(color);
        for (int i = 0; i < lines.Length; i++)
        {
            g.DrawString(lines[i], Theme.GetFont(size), brush,
                new PointF(location.X, location.Y + i * lineHeight), StringFormat.GenericTypographic);
        }
    }
}

/// <summary>Vùng bị che bằng ô vuông mosaic. Vùng che càng lớn thì ô vuông càng to.</summary>
/// <param name="getMap">Lấy bản mosaic có cỡ ô cho trước.</param>
internal sealed class MosaicAnnotation(
    Point start, Size imageSize, int minBlock, int maxBlock, Func<int, MosaicMap> getMap) : Annotation
{
    private readonly Point _start = start;
    private Point _end = start;

    private Rectangle Area => Rectangle.Intersect(
        FromPoints(_start, _end), new Rectangle(Point.Empty, imageSize));

    public override Rectangle Bounds => Rectangle.Inflate(FromPoints(_start, _end), 2, 2);

    public override bool IsEmpty => Area.Width < 3 || Area.Height < 3;

    public override void DragTo(Point p) => _end = p;

    public override void Draw(Graphics g)
    {
        var area = Area;
        if (area.Width > 0 && area.Height > 0)
            getMap(BlockFor(area)).Draw(g, area);
    }

    /// <summary>
    /// Chữ to vẫn đọc được nếu ô mosaic quá nhỏ. Vì vậy mỗi ô phải bằng ít nhất 1/3
    /// cạnh ngắn của vùng che (tối đa maxBlock). Chỉ dùng vài cỡ để không phải tạo quá nhiều bản mosaic.
    /// </summary>
    private int BlockFor(Rectangle area)
    {
        int needed = Math.Min(maxBlock, Math.Min(area.Width, area.Height) / 3);
        int block = minBlock;
        while (block < needed)
            block = Math.Min(maxBlock, block * 3 / 2);
        return block;
    }
}

/// <summary>
/// Bản thu nhỏ của ảnh, mỗi pixel là màu trung bình của một ô mosaic. Vì chỉ lưu
/// bản thu nhỏ nên dùng nhiều cỡ ô khác nhau cũng không tốn bộ nhớ.
/// </summary>
internal sealed class MosaicMap : IDisposable
{
    private readonly int _block;
    private readonly Bitmap _cells;

    public Size ImageSize { get; }

    public MosaicMap(Bitmap source, int block)
    {
        _block = block;
        ImageSize = source.Size;

        int width = source.Width, height = source.Height;
        var pixels = new int[width * height];
        var read = source.LockBits(new Rectangle(0, 0, width, height), ImageLockMode.ReadOnly, PixelFormat.Format32bppPArgb);
        try
        {
            Marshal.Copy(read.Scan0, pixels, 0, pixels.Length);
        }
        finally
        {
            source.UnlockBits(read);
        }

        int columns = (width + block - 1) / block, rows = (height + block - 1) / block;
        var cells = new int[columns * rows];
        for (int row = 0; row < rows; row++)
        {
            int top = row * block, bottom = Math.Min(top + block, height);
            for (int column = 0; column < columns; column++)
            {
                int left = column * block, right = Math.Min(left + block, width);
                long r = 0, g = 0, b = 0;
                for (int y = top; y < bottom; y++)
                {
                    for (int i = y * width + left; i < y * width + right; i++)
                    {
                        int c = pixels[i];
                        r += (c >> 16) & 255;
                        g += (c >> 8) & 255;
                        b += c & 255;
                    }
                }

                int count = (bottom - top) * (right - left);
                cells[row * columns + column] = unchecked((int)0xFF000000)
                    | ((int)(r / count) << 16) | ((int)(g / count) << 8) | (int)(b / count);
            }
        }

        _cells = new Bitmap(columns, rows, PixelFormat.Format32bppPArgb);
        var write = _cells.LockBits(new Rectangle(0, 0, columns, rows), ImageLockMode.WriteOnly, PixelFormat.Format32bppPArgb);
        try
        {
            Marshal.Copy(cells, 0, write.Scan0, cells.Length);
        }
        finally
        {
            _cells.UnlockBits(write);
        }
    }

    /// <summary>Vẽ mosaic lên một vùng. Các ô luôn nằm trên cùng một lưới nên không bị nhảy khi kéo.</summary>
    public void Draw(Graphics g, Rectangle area)
    {
        if (area.Width <= 0 || area.Height <= 0)
            return;

        // Lấy trọn các ô chạm vào vùng này, rồi cắt phần thừa ở mép.
        var cells = Rectangle.FromLTRB(
            area.Left / _block, area.Top / _block,
            (area.Right + _block - 1) / _block, (area.Bottom + _block - 1) / _block);
        var target = new Rectangle(
            cells.X * _block, cells.Y * _block, cells.Width * _block, cells.Height * _block);

        var state = g.Save();
        g.IntersectClip(area);
        g.SmoothingMode = SmoothingMode.None;
        g.InterpolationMode = InterpolationMode.NearestNeighbor;
        g.PixelOffsetMode = PixelOffsetMode.Half;
        g.DrawImage(_cells, target, cells, GraphicsUnit.Pixel);
        g.Restore(state);
    }

    public void Dispose() => _cells.Dispose();
}
