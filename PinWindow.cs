using System.Drawing.Drawing2D;

namespace SnippingTool;

/// <summary>
/// Ảnh được ghim nổi trên các cửa sổ khác. Kéo để di chuyển, lăn chuột để
/// phóng to hoặc thu nhỏ, bấm đúp hoặc Esc để đóng, chuột phải để mở menu.
/// </summary>
internal sealed class PinWindow : Form
{
    private readonly Bitmap _image;
    private readonly ContextMenuStrip _menu = new();
    private float _zoom = 1f;
    private Point? _grab;

    /// <param name="image">Cửa sổ này sẽ tự Dispose ảnh khi đóng.</param>
    /// <param name="screenLocation">Vị trí của ảnh trên màn hình.</param>
    public PinWindow(Bitmap image, Point screenLocation)
    {
        _image = image;

        Text = "Ảnh đã ghim";
        AutoScaleMode = AutoScaleMode.None;
        FormBorderStyle = FormBorderStyle.None;
        StartPosition = FormStartPosition.Manual;
        ShowInTaskbar = false;
        TopMost = true;
        DoubleBuffered = true;
        Cursor = Cursors.SizeAll;
        Bounds = new Rectangle(screenLocation, image.Size);

        _menu.Items.Add("Sao chép", null, (_, _) => ImageExport.TryCopy(_image));
        _menu.Items.Add("Lưu ảnh...", null, (_, _) => ImageExport.SaveWithDialog(this, _image));
        _menu.Items.Add("Về kích thước gốc", null, (_, _) => SetZoom(1f, new Point(Width / 2, Height / 2)));
        _menu.Items.Add(new ToolStripSeparator());
        foreach (int percent in new[] { 100, 75, 50 })
            _menu.Items.Add($"Độ rõ {percent}%", null, (_, _) => Opacity = percent / 100.0);
        _menu.Items.Add(new ToolStripSeparator());
        _menu.Items.Add("Đóng", null, (_, _) => Close());
        ContextMenuStrip = _menu;
    }

    private void SetZoom(float zoom, Point anchor)
    {
        // Không thu nhỏ quá mức, để luôn bấm trúng được ảnh.
        float smallest = Math.Min(1f, 40f / Math.Min(_image.Width, _image.Height));
        zoom = Math.Clamp(zoom, Math.Max(0.2f, smallest), 4f);

        // Giữ nguyên điểm ảnh nằm dưới con trỏ.
        float ratio = zoom / _zoom;
        var location = new Point(
            Left + (int)Math.Round(anchor.X - anchor.X * ratio),
            Top + (int)Math.Round(anchor.Y - anchor.Y * ratio));
        _zoom = zoom;
        Bounds = new Rectangle(location, new Size(
            Math.Max(1, (int)Math.Round(_image.Width * zoom)),
            Math.Max(1, (int)Math.Round(_image.Height * zoom))));
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.PixelOffsetMode = PixelOffsetMode.Half;
        g.InterpolationMode = _zoom == 1f ? InterpolationMode.NearestNeighbor : InterpolationMode.HighQualityBilinear;
        g.DrawImage(_image, ClientRectangle, new Rectangle(Point.Empty, _image.Size), GraphicsUnit.Pixel);

        g.PixelOffsetMode = PixelOffsetMode.Default;
        using var border = new Pen(Theme.Accent);
        g.DrawRectangle(border, 0, 0, ClientSize.Width - 1, ClientSize.Height - 1);
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (e.Button != MouseButtons.Left)
            return;
        if (e.Clicks == 2)
            Close();
        else
            _grab = e.Location;
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        if (_grab is { } grab)
            Location = new Point(Left + e.X - grab.X, Top + e.Y - grab.Y);
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        _grab = null;
    }

    protected override void OnMouseWheel(MouseEventArgs e)
    {
        base.OnMouseWheel(e);
        SetZoom(_zoom * (e.Delta > 0 ? 1.1f : 1 / 1.1f), e.Location);
    }

    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        switch (keyData)
        {
            case Keys.Escape:
                Close();
                return true;
            case Keys.Control | Keys.C:
                ImageExport.TryCopy(_image);
                return true;
            case Keys.Control | Keys.S:
                ImageExport.SaveWithDialog(this, _image);
                return true;
        }
        return base.ProcessCmdKey(ref msg, keyData);
    }

    protected override void WndProc(ref Message m)
    {
        // Giữ nguyên kích thước ảnh khi kéo sang màn hình có tỉ lệ phóng to khác.
        if (m.Msg == Native.WM_DPICHANGED)
            return;
        base.WndProc(ref m);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _menu.Dispose();
            _image.Dispose();
        }
        base.Dispose(disposing);
    }
}
