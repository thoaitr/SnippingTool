using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;

namespace SnippingTool;

/// <summary>
/// Lớp phủ trên tất cả màn hình: quét chọn vùng, vẽ trực tiếp lên vùng chọn,
/// rồi bấm ✓ để sao chép. Toạ độ chuột trùng với toạ độ của ảnh chụp.
/// </summary>
internal class CaptureOverlay : Form
{
    private enum Stage { Choosing, Selecting, Editing }
    private enum Mode { Rect, Freeform, Window, Fullscreen }
    private enum DragKind { None, Select, Freeform, Move, Resize, Draw, Slider }
    private enum Flyout { None, Pen, Shape, Style }
    private enum TipSide { Below, Above, Left, Right }

    private sealed record UiItem(string Id, string Tip);
    private sealed record UiButton(string Id, string Tip, Rectangle Bounds);

    /// <param name="TipSides">Các phía có thể đặt chú thích, phía ưu tiên đứng trước.</param>
    private sealed record UiPanel(Rectangle Bounds, List<UiButton> Buttons, TipSide[] TipSides)
    {
        /// <summary>Vùng bấm và kéo của thanh cỡ nét. Để trống nếu bảng này không có thanh kéo.</summary>
        public Rectangle Slider { get; init; }
    }

    // Kích thước ở tỉ lệ 100%. Khi vẽ sẽ nhân với tỉ lệ phóng to của màn hình.
    private const int ButtonSize = 40;
    private const int PanelPadding = 4;
    private const int IconSize = 20;
    private const int MinSelection = 3;
    private const int MagnifierColumns = 21; // Số lẻ để có một pixel ở chính giữa.
    private const int MagnifierRows = 13;
    private const int MagnifierInfo = 92;
    private const int MagnifierMinWidth = 210;
    private const int DefaultZoom = 1;

    // Cỡ của mỗi pixel phóng to ở từng mức zoom. Mức 0 chỉ hiện mã màu và tên màu.
    private static readonly int[] ZoomCells = [0, 10, 16, 22, 28];


    private const int SliderLabel = 24;
    private const int SliderHeight = 30;

    // Giới hạn của thanh kéo cỡ nét, tính bằng pixel ở tỉ lệ 100%.
    private const int MinSize = 1;
    private const int MaxSize = 20;

    private const int MaxMosaicBlock = 64;
    private const int MinTextSize = 8;

    private static readonly TipSide[] TipsBelow = [TipSide.Below, TipSide.Above];
    private static readonly TipSide[] TipsBeside = [TipSide.Left, TipSide.Right];

    private static readonly UiItem[] ModeItems =
    [
        new("mode-rect", "Vùng chữ nhật (1)"),
        new("mode-free", "Vẽ tự do (2)"),
        new("mode-window", "Cửa sổ (3)"),
        new("mode-full", "Toàn màn hình (4)"),
        new("cancel", "Đóng (Esc)"),
    ];

    private static readonly UiItem[] ToolItems =
    [
        new("text", "Viết chữ"),
        new("pen", "Bút vẽ, bút dạ quang"),
        new("shape", "Khung, mũi tên, elip, đường thẳng"),
        new("number", "Đánh số 1, 2, 3"),
        new("mosaic", "Làm mờ"),
        new("style", "Màu và cỡ nét"),
        new("undo", "Hoàn tác (Ctrl+Z)"),
    ];

    private static readonly UiItem[] ActionItems =
    [
        new("cancel", "Hủy (Esc)"),
        new("pin", "Ghim ảnh lên màn hình"),
        new("ocr", "Lấy chữ từ ảnh"),
        new("save", "Lưu ảnh (Ctrl+S)"),
        new("copy", "Sao chép (Ctrl+C)"),
        new("done", "Xong và sao chép (Enter)"),
    ];

    private static readonly UiItem[] PenItems =
    [
        new("tool-pen", "Bút vẽ"),
        new("tool-highlighter", "Bút dạ quang"),
    ];

    private static readonly UiItem[] ShapeItems =
    [
        new("tool-rect", "Khung chữ nhật"),
        new("tool-arrow", "Mũi tên"),
        new("tool-ellipse", "Elip"),
        new("tool-line", "Đường thẳng"),
    ];

    private static readonly UiItem[] StyleItems =
        [.. Theme.Palette.Select((color, i) => new UiItem($"color-{i}", color.Name))];

    // Hướng của 8 nút chỉnh kích thước, theo chiều kim đồng hồ từ góc trên bên trái.
    private static readonly (int X, int Y)[] Handles =
        [(-1, -1), (0, -1), (1, -1), (1, 0), (1, 1), (0, 1), (-1, 1), (-1, 0)];

    private static readonly Cursor[] HandleCursors =
    [
        Cursors.SizeNWSE, Cursors.SizeNS, Cursors.SizeNESW, Cursors.SizeWE,
        Cursors.SizeNWSE, Cursors.SizeNS, Cursors.SizeNESW, Cursors.SizeWE,
    ];

    // Nhớ lựa chọn gần nhất cho lần chụp sau, đến khi thoát app.
    private static int s_color;
    private static int s_size = 4;
    private static Tool s_penTool = Tool.Pen;
    private static Tool s_shapeTool = Tool.Arrow;

    private readonly ScreenSnapshot _shot;
    private readonly ScreenLayer _sharpLayer;
    private readonly ScreenLayer _dimmedLayer;
    private readonly Dictionary<int, MosaicMap> _mosaics = [];
    private readonly System.Windows.Forms.Timer _toastTimer = new() { Interval = 1800 };

    private readonly List<UiPanel> _panels = [];
    private readonly List<Annotation> _items = [];
    private readonly Stack<Annotation> _redo = new();

    private Stage _stage = Stage.Choosing;
    private Mode _mode = Mode.Rect;
    private DragKind _drag = DragKind.None;
    private Flyout _flyout = Flyout.None;
    private Tool _tool = Tool.None;

    private Point _cursor;
    private int _zoom = DefaultZoom;
    private int _wheelDelta;
    private bool _recapture;
    private bool _rightPressed;
    private Rectangle _closedPanel;
    private Rectangle _selection;
    private Rectangle? _target;
    private readonly List<Point> _freePoints = [];
    private GraphicsPath? _freePath;

    private Point _dragStart;
    private Rectangle _dragSelection;
    private int _dragHandle;
    private Annotation? _draft;
    private TextBox? _textBox;
    private Point _textAnchor;

    private float _uiScale = 1f;
    private UiButton? _hover;
    private Rectangle _tipBounds;
    private string? _toast;
    private Rectangle _toastBounds;
    private bool _busy;

    /// <summary>Thông báo hiện ở khay hệ thống, ví dụ sau khi lưu ảnh.</summary>
    public event Action<string>? Notice;

    /// <param name="snapshot">Lớp phủ sẽ tự Dispose ảnh chụp này khi đóng.</param>
    public CaptureOverlay(ScreenSnapshot snapshot)
    {
        _shot = snapshot;
        _sharpLayer = new ScreenLayer(snapshot.Image);
        using (var dimmed = CreateDimmed(snapshot.Image))
            _dimmedLayer = new ScreenLayer(dimmed);

        // Giữ lại bộ đệm cỡ toàn màn hình để không phải tạo mới ở mỗi lần vẽ.
        BufferedGraphicsManager.Current.MaximumBuffer = snapshot.Image.Size + new Size(1, 1);

        Text = AppInfo.Name;
        AutoScaleMode = AutoScaleMode.None;
        FormBorderStyle = FormBorderStyle.None;
        StartPosition = FormStartPosition.Manual;
        ShowInTaskbar = false;
        TopMost = true;
        Cursor = Cursors.Cross;
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint
            | ControlStyles.OptimizedDoubleBuffer | ControlStyles.Opaque, true);
        Bounds = new Rectangle(snapshot.Origin, snapshot.Image.Size);

        _toastTimer.Tick += (_, _) => HideToast();

        var mouse = Cursor.Position;
        _cursor = ClampToImage(new Point(mouse.X - snapshot.Origin.X, mouse.Y - snapshot.Origin.Y));
        RebuildUi();
    }

    private Rectangle ImageBounds => new(Point.Empty, _shot.Image.Size);

    private static Color StyleColor => Theme.Palette[s_color].Color;

    // Cỡ của các công cụ khác, tính theo cỡ nét đang chọn.
    private static int HighlighterWidth => 4 + 4 * s_size;
    private static int TextSize => 10 + 3 * s_size;
    private static int NumberRadius => 8 + 2 * s_size;

    // Cỡ ô mosaic nhỏ nhất. Nét mảnh cũng không được làm mờ yếu đi, để không lộ chữ bị che.
    private static int MosaicBlock => Math.Max(16, 4 + 3 * s_size);

    private float SelectionScale => MonitorFor(_selection).Scale;

    // ---------------------------------------------------------------- Cửa sổ

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        // Đặt lại vị trí và kích thước để chắc chắn phủ kín mọi màn hình.
        Native.SetWindowPos(Handle, Native.HWND_TOPMOST,
            _shot.Origin.X, _shot.Origin.Y, _shot.Image.Width, _shot.Image.Height, 0);
        Native.SetForegroundWindow(Handle);
        Activate();
    }

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        _drag = DragKind.None; // Đóng giữa lúc đang kéo thì bỏ luôn thao tác kéo.
        base.OnFormClosed(e);
    }

    protected override void WndProc(ref Message m)
    {
        // Không để Windows đổi kích thước lớp phủ khi các màn hình có tỉ lệ khác nhau.
        if (m.Msg == Native.WM_DPICHANGED)
            return;
        base.WndProc(ref m);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _toastTimer.Dispose();
            _freePath?.Dispose();
            foreach (var mosaic in _mosaics.Values)
                mosaic.Dispose();
            _sharpLayer.Dispose();
            _dimmedLayer.Dispose();
            _shot.Dispose();
        }
        base.Dispose(disposing);
        if (disposing)
            BufferedGraphicsManager.Current.Invalidate();
    }

    // ----------------------------------------------------------------- Chuột

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        _rightPressed = false; // Nhấn thêm nút khác thì hủy lần nhấn chuột phải đang chờ thả.
        if (e.Button == MouseButtons.Middle)
        {
            // Nhấn nút giữa: phóng to dần ô pick màu, hết mức thì về cỡ ban đầu.
            if (MagnifierVisible)
                SetZoom(_zoom + 1 < ZoomCells.Length ? _zoom + 1 : DefaultZoom);
            return;
        }
        if (_drag != DragKind.None || _busy)
            return;

        var p = ClampToImage(e.Location);
        MoveCursorTo(p);

        if (e.Button == MouseButtons.Right)
        {
            // Chỉ xử lý khi thả nút. Nếu đóng ngay lúc nhấn, app bên dưới sẽ nhận
            // lần thả nút và có thể mở menu chuột phải.
            _rightPressed = true;
            return;
        }
        if (e.Button != MouseButtons.Left)
            return;

        // Nhấp đúp vào nút trong bảng con: lần nhấp thứ hai rơi vào chỗ bảng vừa đóng.
        var closedPanel = _closedPanel;
        _closedPanel = Rectangle.Empty;
        if (e.Clicks == 2 && closedPanel.Contains(p))
            return;

        var (panel, button) = HitUi(p);
        if (panel is not null)
        {
            if (panel.Slider.Contains(p))
            {
                _drag = DragKind.Slider;
                SetSizeFromSlider(p.X);
            }
            else if (button is not null && IsEnabled(button.Id))
            {
                OnButton(button.Id);
                if (!IsDisposed && !_panels.Exists(other => other.Bounds == panel.Bounds))
                    _closedPanel = panel.Bounds;
            }
            return;
        }

        if (_textBox is not null)
        {
            CommitText();
            return;
        }

        if (_flyout != Flyout.None)
        {
            _flyout = Flyout.None;
            RebuildUi();
        }

        if (_stage == Stage.Choosing)
            BeginSelecting(p);
        else if (_stage == Stage.Editing)
            BeginEditing(p, e.Clicks);
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        var p = ClampToImage(e.Location);
        if (p == _cursor)
            return;

        var previousMonitor = MonitorAt(_cursor);
        MoveCursorTo(p);

        switch (_drag)
        {
            case DragKind.Select:
                SetSelection(FromPixels(_dragStart, p));
                break;

            case DragKind.Freeform:
                InvalidateAround(FromPixels(_freePoints[^1], p), 6);
                _freePoints.Add(p);
                break;

            case DragKind.Move:
                var moved = _dragSelection;
                moved.Offset(p.X - _dragStart.X, p.Y - _dragStart.Y);
                SetSelection(ToolbarLayout.Fit(moved, ImageBounds));
                break;

            case DragKind.Resize:
                SetSelection(ResizeSelection(p));
                break;

            case DragKind.Slider:
                SetSizeFromSlider(p.X);
                break;

            case DragKind.Draw when _draft is not null:
                Invalidate(_draft.Bounds);
                _draft.DragTo(p);
                Invalidate(_draft.Bounds);
                break;

            case DragKind.None:
                if (_stage == Stage.Choosing && MonitorAt(p) != previousMonitor)
                    RebuildUi();
                UpdateHover();
                UpdateTarget();
                UpdateCursor();
                break;
        }
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        bool rightClick = e.Button == MouseButtons.Right && _rightPressed;
        if (e.Button == MouseButtons.Right)
            _rightPressed = false;

        if (e.Button == MouseButtons.Left)
        {
            EndDrag();
        }
        else if (_drag != DragKind.None)
        {
            // WinForms ngừng theo dõi chuột sau khi thả bất kỳ nút nào. Nếu vẫn đang kéo
            // bằng nút trái thì theo dõi lại, để vùng chọn không bị chốt sớm.
            _recapture = true;
            BeginInvoke(() =>
            {
                _recapture = false;
                if (_drag != DragKind.None)
                    Capture = true;
            });
        }
        else if (rightClick && !_busy)
        {
            OnRightClick();
        }
    }

    protected override void OnMouseCaptureChanged(EventArgs e)
    {
        base.OnMouseCaptureChanged(e);
        // Ví dụ: người dùng bấm Alt+Tab khi đang kéo. Nếu lớp phủ đang đóng thì
        // ảnh chụp đã được giải phóng, nên không xử lý tiếp.
        if (!Capture && !_recapture && !Disposing && !IsDisposed)
            EndDrag();
    }

    /// <summary>Lăn chuột lên để phóng to ô pick màu, lăn xuống để thu nhỏ.</summary>
    protected override void OnMouseWheel(MouseEventArgs e)
    {
        base.OnMouseWheel(e);
        if (!MagnifierVisible)
            return;

        // Một số chuột và touchpad gửi nhiều bước nhỏ, nên cộng dồn đủ một nấc mới đổi mức zoom.
        if (Math.Sign(e.Delta) != Math.Sign(_wheelDelta))
            _wheelDelta = 0;
        _wheelDelta += e.Delta;
        int notch = SystemInformation.MouseWheelScrollDelta;
        int steps = _wheelDelta / notch;
        _wheelDelta -= steps * notch;
        SetZoom(_zoom + steps);
    }

    private void SetZoom(int zoom)
    {
        zoom = Math.Clamp(zoom, 0, ZoomCells.Length - 1);
        if (zoom == _zoom)
            return;
        Invalidate(MagnifierBounds(_cursor));
        _zoom = zoom;
        Invalidate(MagnifierBounds(_cursor));
    }

    private void OnRightClick()
    {
        if (_textBox is not null)
            CancelText();
        else if (_stage == Stage.Choosing)
            Close();
        else if (_items.Count == 0) // Đã vẽ thì giữ lại, tránh mất công vẽ.
            BackToChoosing();
    }

    private void BeginSelecting(Point p)
    {
        switch (_mode)
        {
            case Mode.Rect:
                _stage = Stage.Selecting;
                _drag = DragKind.Select;
                _dragStart = p;
                _selection = new Rectangle(p, new Size(1, 1));
                break;

            case Mode.Freeform:
                _stage = Stage.Selecting;
                _drag = DragKind.Freeform;
                _freePoints.Clear();
                _freePoints.Add(p);
                break;

            default:
                UpdateTarget();
                if (_target is { } target)
                    FinishSelection(target);
                return;
        }

        RebuildUi();
        Invalidate();
    }

    private void BeginEditing(Point p, int clicks)
    {
        int handle = HitHandle(p);
        if (handle >= 0)
        {
            BeginDrag(DragKind.Resize, p);
            _dragHandle = handle;
            return;
        }

        if (_tool == Tool.None && clicks == 2 && _selection.Contains(p))
        {
            Finish();
            return;
        }

        if (CanMoveAt(p))
        {
            BeginDrag(DragKind.Move, p);
            return;
        }

        if (_tool == Tool.None || !_selection.Contains(p))
            return;

        float scale = SelectionScale;
        float width = s_size * scale;
        switch (_tool)
        {
            case Tool.Text:
                BeginText(p);
                return;

            case Tool.Number:
                int next = _items.OfType<NumberAnnotation>().Count() + 1;
                AddItem(new NumberAnnotation(p, next, StyleColor, NumberRadius * scale));
                return;

            case Tool.Pen:
                _draft = new StrokeAnnotation(p, StyleColor, width);
                break;

            case Tool.Highlighter:
                _draft = new StrokeAnnotation(p, Color.FromArgb(110, StyleColor), HighlighterWidth * scale);
                break;

            case Tool.Mosaic:
                _draft = new MosaicAnnotation(p, _shot.Image.Size,
                    Px(MosaicBlock, scale), Px(MaxMosaicBlock, scale), GetMosaic);
                break;

            default:
                _draft = new ShapeAnnotation(_tool, p, StyleColor, width);
                break;
        }

        _drag = DragKind.Draw;
        Invalidate(_draft.Bounds);
    }

    private void BeginDrag(DragKind kind, Point p)
    {
        _drag = kind;
        _dragStart = p;
        _dragSelection = _selection;
        RebuildUi(); // Ẩn thanh công cụ khi đang di chuyển hoặc chỉnh kích thước.
    }

    private void EndDrag()
    {
        var kind = _drag;
        _drag = DragKind.None;

        switch (kind)
        {
            case DragKind.None:
                return;

            case DragKind.Select:
                FinishSelection(_selection);
                return;

            case DragKind.Freeform:
                FinishFreeform();
                return;

            case DragKind.Slider:
                UpdateHover();
                UpdateCursor();
                _textBox?.Focus(); // Để gõ tiếp được ngay sau khi chỉnh cỡ chữ.
                return;

            case DragKind.Draw:
                var draft = _draft;
                _draft = null;
                if (draft is not null)
                {
                    Invalidate(draft.Bounds);
                    if (!draft.IsEmpty)
                        AddItem(draft);
                }
                return;

            default:
                RebuildUi();
                UpdateCursor();
                Invalidate();
                return;
        }
    }

    // ------------------------------------------------------------- Vùng chọn

    private void FinishFreeform()
    {
        if (_freePoints.Count < 3)
        {
            BackToChoosing();
            return;
        }

        var path = new GraphicsPath();
        path.AddPolygon(_freePoints.ToArray());
        _freePath?.Dispose();
        _freePath = path;
        FinishSelection(Rectangle.Ceiling(path.GetBounds()));
    }

    private void FinishSelection(Rectangle area)
    {
        area.Intersect(ImageBounds);
        if (area.Width < MinSelection || area.Height < MinSelection)
        {
            BackToChoosing();
            return;
        }

        _selection = area;
        _target = null;
        _stage = Stage.Editing;
        RebuildUi();
        UpdateCursor();
        Invalidate();
    }

    private void BackToChoosing()
    {
        _stage = Stage.Choosing;
        _drag = DragKind.None;
        _flyout = Flyout.None;
        _tool = Tool.None;
        _selection = Rectangle.Empty;
        _freePoints.Clear();
        _freePath?.Dispose();
        _freePath = null;
        _redo.Clear();
        RebuildUi();
        UpdateTarget();
        UpdateCursor();
        Invalidate();
    }

    private void SetMode(Mode mode)
    {
        _mode = mode;
        UpdateTarget();
        RebuildUi();
    }

    private void SetSelection(Rectangle area)
    {
        if (area == _selection)
            return;
        Invalidate(SelectionDirtyArea());
        _selection = area;
        Invalidate(SelectionDirtyArea());
    }

    private Rectangle ResizeSelection(Point p)
    {
        int left = _dragSelection.Left, top = _dragSelection.Top;
        int right = _dragSelection.Right, bottom = _dragSelection.Bottom;
        var (x, y) = Handles[_dragHandle];

        if (x < 0) left = p.X;
        if (x > 0) right = p.X + 1;
        if (y < 0) top = p.Y;
        if (y > 0) bottom = p.Y + 1;

        // Kéo qua cạnh đối diện thì lật vùng chọn lại.
        if (left > right) (left, right) = (right, left);
        if (top > bottom) (top, bottom) = (bottom, top);

        var area = new Rectangle(left, top,
            Math.Max(MinSelection, right - left), Math.Max(MinSelection, bottom - top));
        return ToolbarLayout.Fit(area, ImageBounds);
    }

    /// <summary>Phím mũi tên: di chuyển vùng chọn. Thêm Shift: chỉnh kích thước.</summary>
    private void NudgeSelection(int dx, int dy, bool resize)
    {
        if (_freePath is not null)
            return;

        var area = _selection;
        if (resize)
        {
            area.Width = Math.Clamp(area.Width + dx, MinSelection, ImageBounds.Right - area.X);
            area.Height = Math.Clamp(area.Height + dy, MinSelection, ImageBounds.Bottom - area.Y);
        }
        else
        {
            area.Offset(dx, dy);
            area = ToolbarLayout.Fit(area, ImageBounds);
        }
        SetSelection(area);
        RebuildUi();
    }

    /// <summary>Cập nhật cửa sổ hoặc màn hình sẽ được chọn khi bấm chuột.</summary>
    private void UpdateTarget()
    {
        Rectangle? target = null;
        if (_stage == Stage.Choosing && HitUi(_cursor).Panel is null)
        {
            if (_mode == Mode.Fullscreen)
            {
                target = MonitorAt(_cursor).Bounds;
            }
            else if (_mode == Mode.Window)
            {
                target = MonitorAt(_cursor).Bounds;
                foreach (var window in _shot.Windows)
                {
                    if (!window.Contains(_cursor))
                        continue;
                    target = window;
                    break;
                }
            }
        }

        if (target == _target)
            return;
        if (_target is { } old)
            InvalidateAround(old, 6);
        _target = target;
        if (target is { } current)
            InvalidateAround(current, 6);
    }

    private Point HandlePoint(int index)
    {
        var (x, y) = Handles[index];
        return new Point(
            x < 0 ? _selection.Left : x > 0 ? _selection.Right - 1 : _selection.Left + _selection.Width / 2,
            y < 0 ? _selection.Top : y > 0 ? _selection.Bottom - 1 : _selection.Top + _selection.Height / 2);
    }

    private int HitHandle(Point p)
    {
        if (_freePath is not null)
            return -1;

        int reach = Px(9, SelectionScale);
        for (int i = 0; i < Handles.Length; i++)
        {
            var handle = HandlePoint(i);
            if (Math.Abs(handle.X - p.X) <= reach && Math.Abs(handle.Y - p.Y) <= reach)
                return i;
        }
        return -1;
    }

    /// <summary>
    /// Chưa chọn công cụ thì kéo bên trong để di chuyển vùng chọn.
    /// Đang dùng công cụ vẽ thì chỉ kéo ở đường viền mới di chuyển.
    /// </summary>
    private bool CanMoveAt(Point p)
    {
        if (_freePath is not null)
            return false;
        if (_tool == Tool.None)
            return _selection.Contains(p);

        int reach = Px(4, SelectionScale);
        return Rectangle.Inflate(_selection, reach, reach).Contains(p)
            && !Rectangle.Inflate(_selection, -reach, -reach).Contains(p);
    }

    // ------------------------------------------------------- Công cụ và chữ

    private void SetTool(Tool tool)
    {
        CommitText();
        _tool = tool;
        _flyout = Flyout.None;
        RebuildUi();
        UpdateCursor();
    }

    /// <summary>Bấm lại nút đang chọn thì bỏ chọn công cụ.</summary>
    private void ToggleTool(Tool tool) => SetTool(_tool == tool ? Tool.None : tool);

    /// <summary>Nút có bảng con: bấm để chọn và mở bảng, bấm lại khi bảng đang mở để bỏ chọn.</summary>
    private void ToggleToolGroup(Flyout flyout, Tool tool)
    {
        bool isOpen = _flyout == flyout;
        SetTool(isOpen ? Tool.None : tool);
        if (!isOpen)
        {
            _flyout = flyout;
            RebuildUi();
        }
    }

    private void AddItem(Annotation item)
    {
        _items.Add(item);
        _redo.Clear();
        Invalidate(item.Bounds);
        RebuildUi();
    }

    private void Undo()
    {
        if (_textBox is not null)
        {
            CancelText();
            return;
        }
        if (_items.Count == 0)
            return;

        var item = _items[^1];
        _items.RemoveAt(_items.Count - 1);
        _redo.Push(item);
        Invalidate(item.Bounds);
        RebuildUi();
    }

    private void Redo()
    {
        if (!_redo.TryPop(out var item))
            return;
        _items.Add(item);
        Invalidate(item.Bounds);
        RebuildUi();
    }

    private MosaicMap GetMosaic(int block)
    {
        if (!_mosaics.TryGetValue(block, out var mosaic))
            _mosaics[block] = mosaic = new MosaicMap(_shot.Image, block);
        return mosaic;
    }

    // Dùng TextBox thật để gõ tiếng Việt bằng UniKey, EVKey... bình thường.
    private void BeginText(Point p)
    {
        _textAnchor = p;
        _textBox = new TextBox
        {
            Multiline = true,
            WordWrap = true,
            AcceptsReturn = true,
            BorderStyle = BorderStyle.FixedSingle,
            Location = p,
        };
        _textBox.TextChanged += (_, _) => FitTextBox();
        Controls.Add(_textBox);

        // Phải đặt phông sau khi ô chữ đã được tạo. Nếu đặt trước, WinForms sẽ tự
        // phóng to phông thêm một lần nữa trên màn hình có tỉ lệ khác 100%.
        _textBox.CreateControl();
        ApplyStyleToTextBox();
        _textBox.Focus();
        RebuildUi();
    }

    private void ApplyStyleToTextBox()
    {
        if (_textBox is null)
            return;
        _textBox.ForeColor = StyleColor;
        _textBox.BackColor = Theme.ContrastOf(StyleColor);
        FitTextBox();
    }

    /// <summary>
    /// Chọn cỡ chữ và kích thước ô chữ. Chữ tự xuống dòng ở mép vùng chọn. Nếu vẫn
    /// không vừa thì thu nhỏ chữ, để ảnh sao chép không bị mất chữ.
    /// </summary>
    private void FitTextBox()
    {
        if (_textBox is not { } box)
            return;

        float scale = SelectionScale;
        int border = box.Width - box.ClientSize.Width;
        int padding = Px(6, scale);
        int maxWidth = Math.Max(_selection.Width, Px(80, scale));
        int maxHeight = Math.Max(_selection.Height, Px(24, scale));

        // GDI+ vẽ chữ lên ảnh có thể rộng hơn ô nhập một chút, nên chừa thêm 3%.
        int room = (int)((maxWidth - border - padding) * 0.97f);

        // Ô trống hoặc vừa xuống dòng thì vẫn cần chỗ cho một dòng chữ.
        string text = box.Text.Length == 0 || box.Text.EndsWith('\n') ? box.Text + "M" : box.Text;
        int size = Px(TextSize, scale), smallest = Math.Min(size, Px(MinTextSize, scale));
        if (!Fits(size))
        {
            // Tìm cỡ chữ lớn nhất mà vẫn vừa.
            int low = smallest, high = Math.Max(smallest, size - 1);
            while (low < high)
            {
                int middle = (low + high + 1) / 2;
                if (Fits(middle)) low = middle;
                else high = middle - 1;
            }
            size = low;
        }

        while (true)
        {
            var font = Theme.GetFont(size);
            box.Font = font;

            // Luôn tính từ điểm đã bấm, nên khi kéo cỡ chữ to lên rồi nhỏ lại, ô chữ vẫn trở về chỗ cũ.
            int width = Math.Min(maxWidth, Math.Max(Px(80, scale), Measure(size).Width + size + border + padding));
            box.Bounds = ToolbarLayout.Fit(new Rectangle(_textAnchor, new Size(width, box.Height)), _selection);

            // Windows tự thêm lề theo phông chữ. Bỏ lề trái để chữ không bị lệch, còn lề phải
            // dùng để giới hạn chỗ xuống dòng.
            int rightMargin = Math.Max(0, width - border - room);
            Native.SendMessage(box.Handle, Native.EM_SETMARGINS, Native.EC_LEFTMARGIN | Native.EC_RIGHTMARGIN, rightMargin << 16);

            // Đếm số dòng thật trong ô chữ, vì nó có thể ngắt dòng hơi khác với lúc đo.
            int lines = box.GetLineFromCharIndex(box.TextLength) + 1;
            int height = lines * LineHeight(font) + border + padding;
            if (height > maxHeight && size > smallest)
            {
                size--;
                continue;
            }

            var bounds = new Rectangle(_textAnchor, new Size(width, Math.Min(height, maxHeight)));
            box.Bounds = ToolbarLayout.Fit(bounds, _selection);

            // Khi ô chữ đã đủ chỗ thì cuộn về dòng đầu, vì Windows có thể đã cuộn xuống lúc xuống dòng.
            if (height <= maxHeight)
                Native.SendMessage(box.Handle, Native.EM_LINESCROLL, 0, -lines);
            break;
        }
        UpdateTextBoxRegion();

        Size Measure(int pixels) => TextRenderer.MeasureText(text, Theme.GetFont(pixels), new Size(room, int.MaxValue),
            TextFormatFlags.WordBreak | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix);

        bool Fits(int pixels)
        {
            var measured = Measure(pixels);
            return measured.Width <= room && measured.Height + border + padding <= maxHeight;
        }
    }

    private static int LineHeight(Font font) =>
        TextRenderer.MeasureText("M", font, Size.Empty, TextFormatFlags.NoPadding | TextFormatFlags.SingleLine).Height;

    /// <summary>
    /// Khoét ô chữ ở những chỗ trùng với thanh công cụ và chú thích, để ô chữ
    /// dù to vẫn không che mất các nút, thanh kéo và tên màu.
    /// </summary>
    private void UpdateTextBoxRegion()
    {
        if (_textBox is null)
            return;

        var box = _textBox.Bounds;
        Region? region = null;
        foreach (var area in _panels.Select(panel => panel.Bounds).Append(_hover is null ? Rectangle.Empty : _tipBounds))
        {
            if (!area.IntersectsWith(box))
                continue;
            region ??= new Region(new Rectangle(Point.Empty, box.Size));
            region.Exclude(new Rectangle(area.X - box.X, area.Y - box.Y, area.Width, area.Height));
        }

        if (region is not null || _textBox.Region is not null)
            _textBox.Region = region;
    }

    private void CommitText()
    {
        if (_textBox is not { } box)
            return;

        var font = box.Font;
        var lines = ReadLines(box);
        var origin = lines.Length == 0 ? Point.Empty : TextOrigin(box, lines, font);
        RemoveTextBox();

        if (lines.Length > 0)
            AddItem(new TextAnnotation(origin, lines, LineHeight(font), StyleColor, font.Size));
        else
            RebuildUi();
    }

    /// <summary>Lấy từng dòng đúng như đang hiện trong ô chữ, kể cả chỗ tự xuống dòng.</summary>
    private static string[] ReadLines(TextBox box)
    {
        string text = box.Text;
        var lines = new List<string>();
        int start = 0;
        while (start >= 0)
        {
            int next = box.GetFirstCharIndexFromLine(lines.Count + 1);
            lines.Add(text[start..(next < 0 ? text.Length : next)].TrimEnd());
            start = next;
        }

        while (lines.Count > 0 && lines[^1].Length == 0)
            lines.RemoveAt(lines.Count - 1);
        return [.. lines];
    }

    /// <summary>Vị trí thật của chữ trong ô chữ, dời sang trái nếu khi vẽ lên ảnh chữ bị tràn ra ngoài.</summary>
    private Point TextOrigin(TextBox box, string[] lines, Font font)
    {
        int border = (box.Width - box.ClientSize.Width) / 2;
        var first = box.GetPositionFromCharIndex(0);
        var origin = new Point(
            box.Left + border + Math.Max(0, first.X), box.Top + border + Math.Max(0, first.Y));

        using var g = CreateGraphics();
        g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
        float width = lines.Max(line => g.MeasureString(line, font, PointF.Empty, StringFormat.GenericTypographic).Width);
        int overflow = (int)Math.Ceiling(origin.X + width) - _selection.Right;
        if (overflow > 0)
            origin.X = Math.Max(_selection.Left, origin.X - overflow);
        return origin;
    }

    private void CancelText()
    {
        RemoveTextBox();
        RebuildUi();
    }

    private void RemoveTextBox()
    {
        if (_textBox is not { } box)
            return;

        _textBox = null;
        Controls.Remove(box);
        box.Dispose();
        Focus();
    }

    // ------------------------------------------------------------- Hành động

    private void OnButton(string id)
    {
        if (id.StartsWith("color-"))
        {
            s_color = int.Parse(id["color-".Length..]);
            ApplyStyleToTextBox();
            RebuildUi();
            return;
        }

        switch (id)
        {
            case "mode-rect": SetMode(Mode.Rect); break;
            case "mode-free": SetMode(Mode.Freeform); break;
            case "mode-window": SetMode(Mode.Window); break;
            case "mode-full": SetMode(Mode.Fullscreen); break;

            case "text": ToggleTool(Tool.Text); break;
            case "number": ToggleTool(Tool.Number); break;
            case "mosaic": ToggleTool(Tool.Mosaic); break;
            case "pen": ToggleToolGroup(Flyout.Pen, s_penTool); break;
            case "shape": ToggleToolGroup(Flyout.Shape, s_shapeTool); break;

            case "tool-pen": SetTool(s_penTool = Tool.Pen); break;
            case "tool-highlighter": SetTool(s_penTool = Tool.Highlighter); break;
            case "tool-rect": SetTool(s_shapeTool = Tool.Rect); break;
            case "tool-arrow": SetTool(s_shapeTool = Tool.Arrow); break;
            case "tool-ellipse": SetTool(s_shapeTool = Tool.Ellipse); break;
            case "tool-line": SetTool(s_shapeTool = Tool.Line); break;

            case "style":
                _flyout = _flyout == Flyout.Style ? Flyout.None : Flyout.Style;
                RebuildUi();
                break;

            case "undo": Undo(); break;
            case "cancel": Close(); break;
            case "pin": Pin(); break;
            case "ocr": ReadText(); break;
            case "save": SaveImage(); break;
            case "copy" or "done": Finish(); break;
        }
    }

    /// <summary>Sao chép ảnh rồi đóng lớp phủ, sau đó chỉ cần Ctrl+V để dán.</summary>
    private void Finish()
    {
        using var image = RenderResult();
        if (TryCopy(image))
            Close();
    }

    private void SaveImage()
    {
        using var image = RenderResult();
        if (ImageExport.SaveWithDialog(this, image) is not { } path)
            return;

        ImageExport.TryCopy(image);
        Notice?.Invoke($"Đã lưu: {path}");
        Close();
    }

    private void Pin()
    {
        using var image = RenderResult();
        ImageExport.TryCopy(image);
        var location = new Point(_shot.Origin.X + _selection.X, _shot.Origin.Y + _selection.Y);
        new PinWindow(ImageExport.Flatten(image), location).Show();
        Close();
    }

    private async void ReadText()
    {
        if (!OcrService.IsAvailable)
        {
            ShowToast("Bộ đọc chữ (OCR) chưa được cài.");
            return;
        }
        if (!OcrService.HasCppRuntime)
        {
            ShowToast("Máy thiếu Visual C++ Runtime nên chưa đọc được chữ. Hãy chạy lại bộ cài để tải.");
            return;
        }

        _busy = true;
        ShowToast("Đang đọc chữ...", autoHide: false);
        try
        {
            using var image = RenderResult();
            string text = await Task.Run(() => OcrService.Read(image));
            if (IsDisposed)
                return;

            if (string.IsNullOrWhiteSpace(text))
                ShowToast("Không tìm thấy chữ trong vùng này.");
            else if (!ImageExport.TryCopyText(text))
                ShowToast("Chưa sao chép được chữ. Hãy thử lại.");
            else
            {
                Notice?.Invoke("Đã sao chép chữ. Bấm Ctrl+V để dán.");
                Close();
            }
        }
        catch (Exception ex)
        {
            if (!IsDisposed)
                ShowToast($"Không đọc được chữ: {ex.Message}");
        }
        finally
        {
            _busy = false;
        }
    }

    private void CopyColorCode()
    {
        var color = _shot.Image.GetPixel(_cursor.X, _cursor.Y);
        string code = ToRgb(color);

        if (!ImageExport.TryCopyText(code))
        {
            ShowToast("Chưa sao chép được mã màu. Hãy thử lại.");
        }
        else if (_stage == Stage.Choosing)
        {
            Notice?.Invoke($"Đã sao chép {code} - {ColorNames.Find(color)}. Bấm Ctrl+V để dán.");
            Close();
        }
        else
        {
            // Đang kéo hoặc chỉnh vùng chọn thì không đóng, để không mất vùng chọn và nét vẽ.
            ShowToast($"Đã sao chép {code}");
        }
    }

    private bool TryCopy(Bitmap image)
    {
        if (ImageExport.TryCopy(image))
            return true;
        ShowToast("Chưa sao chép được vì app khác đang dùng clipboard. Hãy thử lại.");
        return false;
    }

    /// <summary>Tạo ảnh kết quả. Phần nằm ngoài nét vẽ tự do sẽ trong suốt.</summary>
    private Bitmap RenderResult()
    {
        CommitText();

        var result = new Bitmap(_selection.Width, _selection.Height, PixelFormat.Format32bppArgb);
        using var g = Graphics.FromImage(result);
        g.TranslateTransform(-_selection.X, -_selection.Y);
        if (_freePath is not null)
            g.SetClip(_freePath);
        DrawPixels(g, _shot.Image, _selection);
        DrawItems(g);
        return result;
    }

    // -------------------------------------------------------------- Bàn phím

    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        if (_textBox is not null)
        {
            switch (keyData)
            {
                case Keys.Escape:
                    CancelText();
                    return true;
                case Keys.Control | Keys.Enter:
                    CommitText();
                    return true;

                // Nếu đang bôi đen chữ thì Ctrl+C vẫn sao chép phần chữ đó như bình thường.
                case Keys.Control | Keys.C when _drag == DragKind.None && _textBox.SelectionLength == 0:
                    Finish();
                    return true;
                case Keys.Control | Keys.S when _drag == DragKind.None:
                    SaveImage();
                    return true;
            }
            return base.ProcessCmdKey(ref msg, keyData);
        }

        if (keyData == Keys.Escape)
        {
            Close();
            return true;
        }
        if (keyData == Keys.C && MagnifierVisible)
        {
            CopyColorCode();
            return true;
        }
        if (_drag != DragKind.None || _busy)
            return true;

        return _stage == Stage.Editing ? OnEditingKey(keyData) : OnChoosingKey(keyData);
    }

    private bool OnChoosingKey(Keys keyData)
    {
        switch (keyData)
        {
            case Keys.D1 or Keys.NumPad1: SetMode(Mode.Rect); return true;
            case Keys.D2 or Keys.NumPad2: SetMode(Mode.Freeform); return true;
            case Keys.D3 or Keys.NumPad3: SetMode(Mode.Window); return true;
            case Keys.D4 or Keys.NumPad4: SetMode(Mode.Fullscreen); return true;

            case Keys.Enter when _target is { } target:
                FinishSelection(target);
                return true;

            // Nhích con trỏ từng pixel để ngắm chính xác bằng kính lúp.
            case Keys.Left: NudgeCursor(-1, 0); return true;
            case Keys.Right: NudgeCursor(1, 0); return true;
            case Keys.Up: NudgeCursor(0, -1); return true;
            case Keys.Down: NudgeCursor(0, 1); return true;
        }
        return false;
    }

    private bool OnEditingKey(Keys keyData)
    {
        bool shift = (keyData & Keys.Shift) != 0;
        switch (keyData)
        {
            case Keys.Enter or (Keys.Control | Keys.C): Finish(); return true;
            case Keys.Control | Keys.S: SaveImage(); return true;
            case Keys.Control | Keys.Z: Undo(); return true;
            case Keys.Control | Keys.Y: Redo(); return true;
        }

        switch (keyData & ~Keys.Shift)
        {
            case Keys.Left: NudgeSelection(-1, 0, shift); return true;
            case Keys.Right: NudgeSelection(1, 0, shift); return true;
            case Keys.Up: NudgeSelection(0, -1, shift); return true;
            case Keys.Down: NudgeSelection(0, 1, shift); return true;
        }
        return false;
    }

    private static void NudgeCursor(int dx, int dy)
    {
        var p = Cursor.Position;
        Cursor.Position = new Point(p.X + dx, p.Y + dy);
    }

    // --------------------------------------------------------- Thanh công cụ

    private void RebuildUi()
    {
        InvalidateUi();
        _panels.Clear();

        if (_stage == Stage.Choosing)
            BuildModeBar();
        else if (_stage == Stage.Editing && _drag is DragKind.None or DragKind.Draw or DragKind.Slider)
            BuildEditBars();

        _hover = null;
        UpdateHover();
        UpdateTextBoxRegion();
        InvalidateUi();
    }

    private void BuildModeBar()
    {
        var monitor = MonitorAt(_cursor);
        _uiScale = monitor.Scale;

        var size = PanelSize(ModeItems.Length, ModeItems.Length);
        var location = new Point(
            monitor.Bounds.X + (monitor.Bounds.Width - size.Width) / 2,
            monitor.Bounds.Y + Px(16, _uiScale));
        AddPanel(new Rectangle(location, size), ModeItems, ModeItems.Length, TipsBelow);
    }

    private void BuildEditBars()
    {
        var monitor = MonitorFor(_selection);
        _uiScale = monitor.Scale;

        var (tools, actions) = ToolbarLayout.Place(
            _selection, monitor.Bounds,
            PanelSize(ToolItems.Length, 1),
            PanelSize(ActionItems.Length, ActionItems.Length),
            Px(10, _uiScale));
        var toolPanel = AddPanel(tools, ToolItems, 1, TipsBeside);
        AddPanel(actions, ActionItems, ActionItems.Length, TipsBelow);

        if (_flyout == Flyout.None)
            return;

        var (anchorId, items, columns) = _flyout switch
        {
            Flyout.Pen => ("pen", PenItems, PenItems.Length),
            Flyout.Shape => ("shape", ShapeItems, ShapeItems.Length),
            _ => ("style", StyleItems, 3),
        };
        var anchor = toolPanel.Buttons.First(b => b.Id == anchorId).Bounds;
        int sliderArea = _flyout == Flyout.Style ? Px(SliderLabel, _uiScale) + Px(SliderHeight, _uiScale) : 0;
        var size = PanelSize(items.Length, columns) + new Size(0, sliderArea);

        int gap = Px(6, _uiScale);
        var (area, onRight) = ToolbarLayout.PlaceFlyout(
            tools, actions, monitor.Bounds, anchor.Y - Px(PanelPadding, _uiScale), size, gap);

        // Bảng màu có nhiều hàng, nên đặt tên màu ở phía ngoài để không che ô màu và thanh dọc.
        TipSide[] tipSides = _flyout == Flyout.Style
            ? [onRight ? TipSide.Right : TipSide.Left, TipSide.Below, TipSide.Above]
            : TipsBelow;
        AddPanel(area, items, columns, tipSides, sliderArea);
    }

    private Size PanelSize(int count, int columns)
    {
        int button = Px(ButtonSize, _uiScale), padding = Px(PanelPadding, _uiScale);
        int rows = (count + columns - 1) / columns;
        return new Size(columns * button + padding * 2, rows * button + padding * 2);
    }

    /// <param name="sliderArea">Chiều cao dành cho thanh kéo ở đầu bảng, hoặc 0 nếu không có.</param>
    private UiPanel AddPanel(Rectangle bounds, UiItem[] items, int columns, TipSide[] tipSides, int sliderArea = 0)
    {
        int button = Px(ButtonSize, _uiScale), padding = Px(PanelPadding, _uiScale);
        var buttons = items.Select((item, i) => new UiButton(item.Id, item.Tip, new Rectangle(
            bounds.X + padding + i % columns * button,
            bounds.Y + padding + sliderArea + i / columns * button,
            button, button))).ToList();

        var panel = new UiPanel(bounds, buttons, tipSides);
        if (sliderArea > 0)
        {
            int label = Px(SliderLabel, _uiScale);
            panel = panel with
            {
                Slider = new Rectangle(
                    bounds.X + padding, bounds.Y + padding + label,
                    bounds.Width - padding * 2, sliderArea - label),
            };
        }
        _panels.Add(panel);
        return panel;
    }

    /// <summary>Phần rãnh của thanh kéo, chừa hai đầu để núm kéo không tràn ra ngoài.</summary>
    private Rectangle SliderTrack(Rectangle slider) => Rectangle.Inflate(slider, -Px(10, _uiScale), 0);

    private void SetSizeFromSlider(int x)
    {
        if (_panels.Find(p => !p.Slider.IsEmpty) is not { } panel)
            return;

        var track = SliderTrack(panel.Slider);
        float ratio = (x - track.Left) / (float)track.Width;
        int size = Math.Clamp((int)Math.Round(MinSize + ratio * (MaxSize - MinSize)), MinSize, MaxSize);
        if (size == s_size)
            return;

        s_size = size;
        ApplyStyleToTextBox();
        InvalidateUi();
    }

    /// <summary>Tìm thanh công cụ và nút tại một điểm. Bảng mở sau nằm trên nên được xét trước.</summary>
    private (UiPanel? Panel, UiButton? Button) HitUi(Point p)
    {
        for (int i = _panels.Count - 1; i >= 0; i--)
        {
            if (_panels[i].Bounds.Contains(p))
                return (_panels[i], _panels[i].Buttons.Find(b => b.Bounds.Contains(p)));
        }
        return (null, null);
    }

    private bool IsEnabled(string id) => id != "undo" || _items.Count > 0 || _textBox is not null;

    private bool IsActive(string id) => id switch
    {
        "mode-rect" => _mode == Mode.Rect,
        "mode-free" => _mode == Mode.Freeform,
        "mode-window" => _mode == Mode.Window,
        "mode-full" => _mode == Mode.Fullscreen,
        "text" => _tool == Tool.Text,
        "number" => _tool == Tool.Number,
        "mosaic" => _tool == Tool.Mosaic,
        "pen" => _tool is Tool.Pen or Tool.Highlighter,
        "shape" => _tool is Tool.Rect or Tool.Arrow or Tool.Ellipse or Tool.Line,
        "style" => _flyout == Flyout.Style,
        _ when id.StartsWith("tool-") => id == ToolId(_tool),
        _ when id.StartsWith("color-") => id == $"color-{s_color}",
        _ => false,
    };

    private static string ToolId(Tool tool) => "tool-" + tool.ToString().ToLowerInvariant();

    private static string IconOf(string id) => id switch
    {
        "pen" => ToolId(s_penTool)["tool-".Length..],
        "shape" => ToolId(s_shapeTool)["tool-".Length..],
        _ when id.StartsWith("tool-") => id["tool-".Length..],
        _ when id.StartsWith("mode-") => id["mode-".Length..],
        _ => id,
    };

    private void UpdateHover()
    {
        var (panel, button) = HitUi(_cursor);
        if (button == _hover)
            return;

        if (_hover is not null)
            Invalidate(_hover.Bounds);
        Invalidate(_tipBounds);

        _hover = button;
        _tipBounds = button is null || panel is null ? Rectangle.Empty : TipBounds(panel, button);

        if (button is not null)
            Invalidate(button.Bounds);
        Invalidate(_tipBounds);
        UpdateTextBoxRegion();
    }

    private Rectangle TipBounds(UiPanel panel, UiButton button)
    {
        if (button.Tip.Length == 0)
            return Rectangle.Empty;

        var size = LabelSize(button.Tip, _uiScale);
        int gap = Px(6, _uiScale);
        int x = button.Bounds.X + (button.Bounds.Width - size.Width) / 2;
        int y = button.Bounds.Y + (button.Bounds.Height - size.Height) / 2;
        var monitor = MonitorAt(button.Bounds.Location).Bounds;

        // Bảng con đang mở luôn được thêm sau cùng.
        var flyout = _flyout == Flyout.None ? Rectangle.Empty : _panels[^1].Bounds;

        // Chọn phía đầu tiên còn đủ chỗ, sao cho chú thích không che các nút và bảng con.
        foreach (var side in panel.TipSides)
        {
            var location = side switch
            {
                TipSide.Below => new Point(x, panel.Bounds.Bottom + gap),
                TipSide.Above => new Point(x, panel.Bounds.Top - gap - size.Height),
                TipSide.Left => new Point(panel.Bounds.Left - gap - size.Width, y),
                _ => new Point(panel.Bounds.Right + gap, y),
            };
            var tip = ToolbarLayout.Fit(new Rectangle(location, size), monitor);
            if (!tip.IntersectsWith(panel.Bounds) && !tip.IntersectsWith(flyout))
                return tip;
        }
        return Rectangle.Empty; // Không còn chỗ trống thì ẩn chú thích.
    }

    private void UpdateCursor()
    {
        Cursor next;
        var (panel, button) = HitUi(_cursor);
        int handle;

        if (panel is not null)
            next = panel.Slider.Contains(_cursor) || (button is not null && IsEnabled(button.Id))
                ? Cursors.Hand : Cursors.Default;
        else if (_stage != Stage.Editing)
            next = Cursors.Cross;
        else if ((handle = HitHandle(_cursor)) >= 0)
            next = HandleCursors[handle];
        else if (CanMoveAt(_cursor))
            next = Cursors.SizeAll;
        else if (_tool != Tool.None && _selection.Contains(_cursor))
            next = _tool == Tool.Text ? Cursors.IBeam : Cursors.Cross;
        else
            next = Cursors.Default;

        if (Cursor != next)
            Cursor = next;
    }

    private void ShowToast(string text, bool autoHide = true)
    {
        HideToast();
        var monitor = _stage == Stage.Editing ? MonitorFor(_selection) : MonitorAt(_cursor);
        var size = LabelSize(text, monitor.Scale);
        _toast = text;
        _toastBounds = ToolbarLayout.Fit(new Rectangle(
            monitor.Bounds.X + (monitor.Bounds.Width - size.Width) / 2,
            monitor.Bounds.Y + Px(90, monitor.Scale),
            size.Width, size.Height), monitor.Bounds);
        Invalidate(_toastBounds);
        if (autoHide)
            _toastTimer.Start();
    }

    private void HideToast()
    {
        _toastTimer.Stop();
        _toast = null;
        Invalidate(_toastBounds);
    }

    // ------------------------------------------------------------------- Vẽ

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        var clip = e.ClipRectangle;
        _dimmedLayer.Draw(g, clip);

        if (_stage == Stage.Choosing)
        {
            if (_target is { } target)
            {
                _sharpLayer.Draw(g, Rectangle.Intersect(target, clip));
                using var pen = new Pen(Theme.Accent, Px(3, MonitorFor(target).Scale)) { Alignment = PenAlignment.Inset };
                g.DrawRectangle(pen, target.X, target.Y, target.Width - 1, target.Height - 1);
            }
        }
        else if (_drag == DragKind.Freeform)
        {
            DrawFreeformLine(g);
        }
        else
        {
            DrawSelection(g, clip);
        }

        foreach (var panel in _panels)
        {
            if (panel.Bounds.IntersectsWith(clip))
                DrawPanel(g, panel);
        }

        if (_hover is not null && _tipBounds.IntersectsWith(clip))
            DrawLabel(g, _hover.Tip, _tipBounds, _uiScale);
        if (MagnifierVisible)
            DrawMagnifier(g, clip);
        if (_toast is not null && _toastBounds.IntersectsWith(clip))
            DrawLabel(g, _toast, _toastBounds, MonitorAt(_toastBounds.Location).Scale);
    }

    private void DrawFreeformLine(Graphics g)
    {
        if (_freePoints.Count < 2)
            return;
        var state = g.Save();
        g.SmoothingMode = SmoothingMode.AntiAlias;
        using var pen = new Pen(Theme.Accent, 3f) { LineJoin = LineJoin.Round };
        g.DrawLines(pen, _freePoints.ToArray());
        g.Restore(state);
    }

    private void DrawSelection(Graphics g, Rectangle clip)
    {
        float scale = SelectionScale;
        var visible = Rectangle.Intersect(_selection, clip);
        if (_freePath is null)
            _sharpLayer.Draw(g, visible);

        var state = g.Save();
        g.IntersectClip(_selection);
        if (_freePath is not null)
        {
            g.SetClip(_freePath, CombineMode.Intersect);
            DrawPixels(g, _shot.Image, visible);
        }
        DrawItems(g);
        g.Restore(state);

        state = g.Save();
        g.SmoothingMode = SmoothingMode.AntiAlias;
        using (var pen = new Pen(Theme.Accent, 2f * scale) { DashStyle = DashStyle.Dash })
        {
            if (_freePath is not null)
                g.DrawPath(pen, _freePath);
            else
                g.DrawRectangle(pen, _selection.X, _selection.Y, _selection.Width - 1, _selection.Height - 1);
        }

        if (_freePath is null && _stage == Stage.Editing)
        {
            float radius = 5f * scale;
            using var brush = new SolidBrush(Theme.Accent);
            for (int i = 0; i < Handles.Length; i++)
            {
                var p = HandlePoint(i);
                g.FillEllipse(brush, p.X - radius, p.Y - radius, radius * 2, radius * 2);
            }
        }
        g.Restore(state);

        DrawLabel(g, SizeText, SizeLabelBounds(), scale);
    }

    private void DrawItems(Graphics g)
    {
        var state = g.Save();
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
        foreach (var item in _items)
            item.Draw(g);
        _draft?.Draw(g);
        g.Restore(state);
    }

    private void DrawPanel(Graphics g, UiPanel panel)
    {
        var state = g.Save();
        g.SmoothingMode = SmoothingMode.AntiAlias;

        using (var background = new SolidBrush(Theme.Panel))
        using (var shape = Theme.RoundedRect(panel.Bounds, Px(8, _uiScale)))
            g.FillPath(background, shape);

        foreach (var button in panel.Buttons)
            DrawButton(g, button);
        if (!panel.Slider.IsEmpty)
            DrawSlider(g, panel.Slider);
        g.Restore(state);
    }

    private void DrawSlider(Graphics g, Rectangle slider)
    {
        var track = SliderTrack(slider);
        float thumb = track.Left + track.Width * (s_size - MinSize) / (float)(MaxSize - MinSize);
        float middle = slider.Y + slider.Height / 2f;
        float thin = 1f * _uiScale, thick = 5f * _uiScale;

        // Rãnh mỏng ở bên trái, dày dần sang phải. Phần đã kéo qua có màu xanh.
        PointF[] wedge =
        [
            new(track.Left, middle - thin), new(track.Right, middle - thick),
            new(track.Right, middle + thick), new(track.Left, middle + thin),
        ];
        using (var rest = new SolidBrush(Theme.DisabledIcon))
            g.FillPolygon(rest, wedge);

        var state = g.Save();
        g.IntersectClip(new RectangleF(track.Left, slider.Y, thumb - track.Left, slider.Height));
        using (var passed = new SolidBrush(Theme.Accent))
            g.FillPolygon(passed, wedge);
        g.Restore(state);

        var center = new PointF(thumb, middle);
        FillCircle(g, center, 9f * _uiScale, Color.White);
        FillCircle(g, center, 7f * _uiScale, Color.FromArgb(205, 205, 210));
        FillCircle(g, center, 6f * _uiScale, StyleColor);

        int label = Px(SliderLabel, _uiScale), inset = Px(6, _uiScale);
        var text = new Rectangle(slider.X + inset, slider.Y - label, slider.Width - inset * 2, label);
        var font = Theme.GetFont(13f * _uiScale);
        const TextFormatFlags flags = TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine
            | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix;
        TextRenderer.DrawText(g, "Cỡ nét", font, text, Color.White, flags | TextFormatFlags.Left);
        TextRenderer.DrawText(g, s_size.ToString(), font, text, Theme.ActiveIcon, flags | TextFormatFlags.Right);
    }

    private void DrawButton(Graphics g, UiButton button)
    {
        string id = button.Id;
        bool enabled = IsEnabled(id);
        bool active = IsActive(id);

        if (active || (enabled && button == _hover))
        {
            using var brush = new SolidBrush(active ? Theme.ButtonActive : Theme.ButtonHover);
            using var shape = Theme.RoundedRect(Rectangle.Inflate(button.Bounds, -Px(2, _uiScale), -Px(2, _uiScale)), Px(6, _uiScale));
            g.FillPath(brush, shape);
        }

        var center = new PointF(button.Bounds.X + button.Bounds.Width / 2f, button.Bounds.Y + button.Bounds.Height / 2f);
        var color = !enabled ? Theme.DisabledIcon
            : id == "done" ? Theme.Done
            : active ? Theme.ActiveIcon
            : Theme.Icon;

        if (id.StartsWith("color-"))
        {
            FillCircle(g, center, 10.5f * _uiScale, Theme.Icon);
            FillCircle(g, center, 9f * _uiScale, Theme.Palette[int.Parse(id["color-".Length..])].Color);
        }
        else if (id == "style")
        {
            // Hình tròn trắng, chấm ở giữa cho biết màu và cỡ đang dùng.
            FillCircle(g, center, 11f * _uiScale, Color.White);
            FillCircle(g, center, 10f * _uiScale, Color.FromArgb(225, 225, 228));
            FillCircle(g, center, (2.5f + 0.35f * s_size) * _uiScale, StyleColor);
        }
        else
        {
            int size = Px(IconSize, _uiScale);
            var box = new Rectangle(
                button.Bounds.X + (button.Bounds.Width - size) / 2,
                button.Bounds.Y + (button.Bounds.Height - size) / 2, size, size);
            Icons.Draw(g, IconOf(id), box, color, _uiScale);
        }

        if (id is "pen" or "shape" or "style")
        {
            // Tam giác nhỏ ở góc cho biết nút này có bảng con.
            float right = button.Bounds.Right - Px(4, _uiScale), bottom = button.Bounds.Bottom - Px(4, _uiScale);
            float side = 5f * _uiScale;
            using var brush = new SolidBrush(color);
            g.FillPolygon(brush, [new PointF(right, bottom - side), new PointF(right, bottom), new PointF(right - side, bottom)]);
        }
    }

    private static void FillCircle(Graphics g, PointF center, float radius, Color color)
    {
        using var brush = new SolidBrush(color);
        g.FillEllipse(brush, center.X - radius, center.Y - radius, radius * 2, radius * 2);
    }

    /// <summary>Vẽ ô pick màu: ảnh phóng to, mã màu RGB và tên màu ngay bên dưới mã.</summary>
    private void DrawMagnifier(Graphics g, Rectangle clip)
    {
        var (box, cell) = MagnifierLayout(_cursor);
        if (!box.IntersectsWith(clip))
            return;

        float scale = MonitorAt(_cursor).Scale;
        var color = _shot.Image.GetPixel(_cursor.X, _cursor.Y);
        var zoom = new Rectangle(
            box.X + (box.Width - MagnifierColumns * cell) / 2, box.Y,
            MagnifierColumns * cell, MagnifierRows * cell);

        int padding = Px(8, scale), line = Px(20, scale), smallLine = Px(18, scale);
        int left = box.X + padding, top = zoom.Bottom + Px(6, scale);
        var swatch = new Rectangle(left, top + Px(2, scale), line * 2 - Px(4, scale), line * 2 - Px(4, scale));

        var state = g.Save();
        using (var background = new SolidBrush(Color.FromArgb(28, 29, 32)))
            g.FillRectangle(background, box);
        if (cell > 0)
            DrawZoomedPixels(g, zoom, cell, Math.Max(1, Px(1, scale)));
        using (var brush = new SolidBrush(color))
            g.FillRectangle(brush, swatch);
        g.DrawRectangle(Pens.White, swatch);
        using (var border = new Pen(Theme.Accent))
            g.DrawRectangle(border, box.X, box.Y, box.Width - 1, box.Height - 1);
        g.Restore(state);

        var muted = Color.FromArgb(180, 184, 192);
        var small = Theme.GetFont(12f * scale);
        int textLeft = swatch.Right + padding;
        int position = top + line * 2 + Px(4, scale);
        DrawInfo(ToRgb(color), textLeft, top, line, Theme.GetFont(14f * scale, FontStyle.Bold), Color.White);
        DrawInfo(ColorNames.Find(color), textLeft, top + line, line, Theme.GetFont(13f * scale), Color.White);
        DrawInfo(_drag is DragKind.Select or DragKind.Resize ? SizeText : $"X: {_cursor.X}   Y: {_cursor.Y}",
            left, position, smallLine, small, muted);
        DrawInfo("C: chép mã  ·  Lăn chuột: zoom", left, position + smallLine, smallLine, small, muted);

        void DrawInfo(string text, int x, int y, int height, Font font, Color textColor) =>
            TextRenderer.DrawText(g, text, font, new Rectangle(x, y, box.Right - x, height), textColor,
                TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
    }

    private void DrawZoomedPixels(Graphics g, Rectangle zoom, int cell, int thickness)
    {
        var source = new Rectangle(
            _cursor.X - MagnifierColumns / 2, _cursor.Y - MagnifierRows / 2, MagnifierColumns, MagnifierRows);
        var visible = Rectangle.Intersect(source, ImageBounds);

        g.InterpolationMode = InterpolationMode.NearestNeighbor;
        g.PixelOffsetMode = PixelOffsetMode.Half;
        g.DrawImage(_shot.Image, new Rectangle(
            zoom.X + (visible.X - source.X) * cell, zoom.Y + (visible.Y - source.Y) * cell,
            visible.Width * cell, visible.Height * cell), visible, GraphicsUnit.Pixel);
        g.PixelOffsetMode = PixelOffsetMode.Default;

        // Đường ngắm mảnh, chừa ô ở giữa để thấy đúng màu của pixel đang chọn.
        var center = new Rectangle(
            zoom.X + MagnifierColumns / 2 * cell, zoom.Y + MagnifierRows / 2 * cell, cell, cell);
        int middleX = center.X + (cell - thickness) / 2, middleY = center.Y + (cell - thickness) / 2;
        using (var cross = new SolidBrush(Color.FromArgb(170, Theme.Accent)))
        {
            g.FillRectangle(cross, zoom.X, middleY, center.Left - zoom.X, thickness);
            g.FillRectangle(cross, center.Right, middleY, zoom.Right - center.Right, thickness);
            g.FillRectangle(cross, middleX, zoom.Y, thickness, center.Top - zoom.Y);
            g.FillRectangle(cross, middleX, center.Bottom, thickness, zoom.Bottom - center.Bottom);
        }
        g.DrawRectangle(Pens.Black, center.X - 1, center.Y - 1, cell + 1, cell + 1);
        g.DrawRectangle(Pens.White, center.X - 2, center.Y - 2, cell + 3, cell + 3);
    }

    private static Size LabelSize(string text, float scale)
    {
        var size = TextRenderer.MeasureText(text, Theme.GetFont(13f * scale));
        return new Size(size.Width + Px(12, scale), size.Height + Px(8, scale));
    }

    private static void DrawLabel(Graphics g, string text, Rectangle bounds, float scale)
    {
        if (bounds.IsEmpty)
            return;

        var state = g.Save();
        g.SmoothingMode = SmoothingMode.AntiAlias;
        using (var background = new SolidBrush(Color.FromArgb(28, 29, 32)))
        using (var shape = Theme.RoundedRect(new Rectangle(bounds.X, bounds.Y, bounds.Width - 1, bounds.Height - 1), Px(5, scale)))
            g.FillPath(background, shape);
        g.Restore(state);

        TextRenderer.DrawText(g, text, Theme.GetFont(13f * scale), bounds, Color.White,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter
            | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
    }

    /// <summary>Vẽ phần ảnh đúng vị trí và đúng tỉ lệ 1:1, không làm nhoè pixel.</summary>
    private static void DrawPixels(Graphics g, Bitmap image, Rectangle area)
    {
        if (area.Width <= 0 || area.Height <= 0)
            return;
        var state = g.Save();
        g.CompositingMode = CompositingMode.SourceCopy;
        g.InterpolationMode = InterpolationMode.NearestNeighbor;
        g.DrawImage(image, area, area, GraphicsUnit.Pixel);
        g.Restore(state);
    }

    private static Bitmap CreateDimmed(Bitmap source)
    {
        var dimmed = new Bitmap(source.Width, source.Height, PixelFormat.Format32bppPArgb);
        using var g = Graphics.FromImage(dimmed);
        DrawPixels(g, source, new Rectangle(Point.Empty, source.Size));
        using var shade = new SolidBrush(Color.FromArgb(120, Color.Black));
        g.FillRectangle(shade, 0, 0, source.Width, source.Height);
        return dimmed;
    }

    // --------------------------------------------------- Vùng cần vẽ lại

    private bool MagnifierVisible => _stage == Stage.Editing
        ? _drag == DragKind.Resize
        : HitUi(_cursor).Panel is null;

    private void MoveCursorTo(Point p)
    {
        if (MagnifierVisible)
            Invalidate(MagnifierBounds(_cursor));
        _cursor = p;
        if (MagnifierVisible)
            Invalidate(MagnifierBounds(_cursor));
    }

    private Rectangle MagnifierBounds(Point p) => MagnifierLayout(p).Box;

    /// <summary>Vị trí ô pick màu và cỡ của mỗi pixel phóng to, khi con trỏ ở điểm p.</summary>
    private (Rectangle Box, int Cell) MagnifierLayout(Point p)
    {
        var monitor = MonitorAt(p);
        var area = monitor.Bounds;
        int offset = Px(20, monitor.Scale), info = Px(MagnifierInfo, monitor.Scale);

        // Không rộng quá nửa màn hình, để luôn đặt được bên cạnh con trỏ mà không che nó.
        int cell = Math.Min(Px(ZoomCells[_zoom], monitor.Scale),
            Math.Min((area.Width / 2 - offset) / MagnifierColumns, (area.Height - info) / MagnifierRows));
        cell = Math.Max(0, cell);

        int width = Math.Max(MagnifierColumns * cell, Px(MagnifierMinWidth, monitor.Scale));
        int height = MagnifierRows * cell + info;
        int x = p.X + offset, y = p.Y + offset;
        if (x + width > area.Right)
            x = p.X - offset - width;
        if (y + height > area.Bottom)
            y = p.Y - offset - height;
        return (ToolbarLayout.Fit(new Rectangle(x, y, width, height), area), cell);
    }

    private string SizeText => $"{_selection.Width} × {_selection.Height}";

    private Rectangle SizeLabelBounds()
    {
        float scale = SelectionScale;
        var size = LabelSize(SizeText, scale);
        int gap = Px(8, scale);
        int y = _selection.Top - gap - size.Height;
        if (y < MonitorAt(_selection.Location).Bounds.Top)
            y = _selection.Top + gap;
        return new Rectangle(new Point(_selection.Left, y), size);
    }

    private Rectangle SelectionDirtyArea()
    {
        int margin = Px(10, SelectionScale);
        return Rectangle.Union(Rectangle.Inflate(_selection, margin, margin), SizeLabelBounds());
    }

    private void InvalidateAround(Rectangle area, int margin) =>
        Invalidate(Rectangle.Inflate(area, margin, margin));

    private void InvalidateUi()
    {
        foreach (var panel in _panels)
            InvalidateAround(panel.Bounds, 2);
        Invalidate(_tipBounds);
    }

    // --------------------------------------------------------- Hàm hỗ trợ

    private MonitorArea MonitorAt(Point p)
    {
        foreach (var monitor in _shot.Monitors)
        {
            if (monitor.Bounds.Contains(p))
                return monitor;
        }

        // Điểm nằm ở khoảng trống (khi các màn hình cao thấp khác nhau): lấy màn hình gần nhất.
        return _shot.Monitors.MinBy(monitor =>
        {
            long dx = p.X - Math.Clamp(p.X, monitor.Bounds.Left, monitor.Bounds.Right - 1);
            long dy = p.Y - Math.Clamp(p.Y, monitor.Bounds.Top, monitor.Bounds.Bottom - 1);
            return dx * dx + dy * dy;
        })!;
    }

    /// <summary>Màn hình chứa góc dưới bên phải của vùng chọn, là nơi hiện thanh công cụ.</summary>
    private MonitorArea MonitorFor(Rectangle area)
    {
        var corner = new Point(Math.Max(area.Left, area.Right - 1), Math.Max(area.Top, area.Bottom - 1));
        var monitor = MonitorAt(corner);
        if (monitor.Bounds.IntersectsWith(area))
            return monitor;

        return _shot.Monitors.MaxBy(m =>
        {
            var common = Rectangle.Intersect(m.Bounds, area);
            return (long)common.Width * common.Height;
        })!;
    }

    private Point ClampToImage(Point p) => new(
        Math.Clamp(p.X, 0, _shot.Image.Width - 1),
        Math.Clamp(p.Y, 0, _shot.Image.Height - 1));

    /// <summary>Hình chữ nhật chứa cả hai pixel.</summary>
    private static Rectangle FromPixels(Point a, Point b) => Rectangle.FromLTRB(
        Math.Min(a.X, b.X), Math.Min(a.Y, b.Y), Math.Max(a.X, b.X) + 1, Math.Max(a.Y, b.Y) + 1);

    private static int Px(int value, float scale) => (int)Math.Round(value * scale);

    private static string ToRgb(Color c) => $"rgb({c.R}, {c.G}, {c.B})";
}
