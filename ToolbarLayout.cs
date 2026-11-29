namespace SnippingTool;

/// <summary>
/// Tính vị trí hai thanh công cụ quanh vùng chọn, sao cho chúng luôn nằm
/// trọn trong một màn hình và không đè lên nhau.
/// </summary>
internal static class ToolbarLayout
{
    public static (Rectangle Tools, Rectangle Actions) Place(
        Rectangle selection, Rectangle monitor, Size tools, Size actions, int gap)
    {
        // Phần vùng chọn nằm trong màn hình này (vùng chọn có thể kéo qua 2 màn hình).
        var visible = Rectangle.Intersect(selection, monitor);
        if (visible.Width <= 0 || visible.Height <= 0)
            visible = new Rectangle(monitor.X + monitor.Width / 2, monitor.Y + monitor.Height / 2, 1, 1);

        // Thanh ngang: ưu tiên bên dưới, rồi bên trên, cuối cùng là bên trong vùng chọn.
        int actionsY = visible.Bottom + gap;
        if (actionsY + actions.Height > monitor.Bottom)
            actionsY = visible.Top - gap - actions.Height;
        if (actionsY < monitor.Top)
            actionsY = visible.Bottom - gap - actions.Height;
        var actionsRect = Fit(new Rectangle(new Point(visible.Right - actions.Width, actionsY), actions), monitor);

        // Thanh dọc: ưu tiên bên phải, rồi bên trái, cuối cùng là bên trong vùng chọn.
        int toolsX = visible.Right + gap;
        if (toolsX + tools.Width > monitor.Right)
            toolsX = visible.Left - gap - tools.Width;
        if (toolsX < monitor.Left)
            toolsX = visible.Right - gap - tools.Width;
        var toolsRect = Fit(new Rectangle(new Point(toolsX, visible.Bottom - tools.Height), tools), monitor);

        if (!toolsRect.IntersectsWith(actionsRect))
            return (toolsRect, actionsRect);

        // Hai thanh đè lên nhau thì dời thanh dọc sang chỗ trống gần nhất.
        Point[] options =
        [
            new(toolsRect.X, actionsRect.Top - gap - tools.Height),
            new(actionsRect.Right + gap, toolsRect.Y),
            new(actionsRect.Left - gap - tools.Width, toolsRect.Y),
            new(toolsRect.X, actionsRect.Bottom + gap),
        ];
        foreach (var location in options)
        {
            var moved = new Rectangle(location, tools);
            if (monitor.Contains(moved))
                return (moved, actionsRect);
        }
        return (toolsRect, actionsRect);
    }

    /// <summary>
    /// Đặt bảng con cạnh thanh dọc, ưu tiên bên phải, sao cho không che thanh dọc
    /// và thanh ngang. Giá trị thứ hai cho biết bảng có nằm bên phải hay không.
    /// </summary>
    public static (Rectangle Area, bool OnRight) PlaceFlyout(
        Rectangle tools, Rectangle actions, Rectangle monitor, int preferredY, Size size, int gap)
    {
        foreach (bool onRight in new[] { true, false })
        {
            int x = onRight ? tools.Right + gap : tools.Left - gap - size.Width;
            var preferred = Fit(new Rectangle(new Point(x, preferredY), size), monitor);
            foreach (int y in new[] { preferred.Y, actions.Top - gap - size.Height, actions.Bottom + gap })
            {
                var area = new Rectangle(new Point(x, y), size);
                if (monitor.Contains(area) && !area.IntersectsWith(actions))
                    return (area, onRight);
            }
        }

        // Màn hình quá nhỏ, không còn chỗ trống: chỉ cần bảng nằm trọn trong màn hình.
        bool fitsRight = tools.Right + gap + size.Width <= monitor.Right;
        int fallbackX = fitsRight ? tools.Right + gap : tools.Left - gap - size.Width;
        return (Fit(new Rectangle(new Point(fallbackX, preferredY), size), monitor), fitsRight);
    }

    /// <summary>Dời hình chữ nhật vào trong vùng cho trước, không đổi kích thước.</summary>
    public static Rectangle Fit(Rectangle r, Rectangle area)
    {
        r.X = Math.Max(area.Left, Math.Min(r.X, area.Right - r.Width));
        r.Y = Math.Max(area.Top, Math.Min(r.Y, area.Bottom - r.Height));
        return r;
    }
}
