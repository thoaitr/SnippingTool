using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Text;
using Tesseract;
using ImageFormat = System.Drawing.Imaging.ImageFormat;

namespace SnippingTool;

/// <summary>Lấy chữ tiếng Việt và tiếng Anh từ ảnh. Chạy ngay trên máy, không gửi ảnh lên mạng.</summary>
internal static class OcrService
{
    private const string DataFolder = "tessdata";
    private const long MaxPixels = 24_000_000;

    // Theo kết quả đo, Tesseract giữ dấu tốt nhất khi mỗi dòng chữ cao khoảng 36 pixel.
    // Phóng chữ lớn lên thêm sẽ dễ làm mất dấu.
    private const double TargetLineHeight = 36;
    private const double MinZoom = 0.5;
    private const double MaxZoom = 3;
    private const double DefaultZoom = 2;

    // Dòng có tỉ lệ từ có dấu thấp hơn mức này được coi là không phải tiếng Việt.
    private const double MinAccentedWords = 0.2;

    private static readonly string[] CppRuntimeFiles = ["vcruntime140.dll", "vcruntime140_1.dll", "msvcp140.dll"];
    private static readonly string DataPath = Path.Combine(AppContext.BaseDirectory, DataFolder);

    private sealed record TextLine(string Text, Rectangle Box, bool StartsParagraph);

    /// <summary>Cách đổi màu ảnh để nền thành trắng và chữ thành đen.</summary>
    private readonly record struct Tone(bool Invert, float Gain);

    public static bool IsAvailable =>
        File.Exists(Path.Combine(DataPath, "vie.traineddata")) &&
        File.Exists(Path.Combine(DataPath, "eng.traineddata"));

    /// <summary>Bộ đọc chữ cần Visual C++ Runtime của Microsoft. Một số máy chưa có.</summary>
    public static bool HasCppRuntime =>
        CppRuntimeFiles.All(name => NativeLibrary.TryLoad(name, out _));

    public static string Read(Bitmap image)
    {
        // Tesseract không mở được đường dẫn có dấu tiếng Việt (ví dụ "D:\Công việc"),
        // nên dùng đường dẫn tương đối tính từ thư mục của app.
        Environment.CurrentDirectory = AppContext.BaseDirectory;

        var tone = FindTone(image);
        using var vietnamese = new TesseractEngine(DataFolder, "vie", EngineMode.LstmOnly);
        using var pix = ToPix(image, ChooseZoom(vietnamese, image, tone), tone);
        var lines = ReadLines(vietnamese, pix);

        // Khi ghép thêm tiếng Anh, Tesseract đọc tiếng Anh tốt hơn nhưng hay làm mất dấu
        // tiếng Việt. Vì vậy chỉ dùng cách này cho những dòng gần như không có dấu.
        if (lines.Exists(line => !IsVietnamese(line.Text)))
        {
            using var both = new TesseractEngine(DataFolder, "vie+eng", EngineMode.LstmOnly);
            var others = ReadLines(both, pix);
            lines = lines.ConvertAll(line =>
                !IsVietnamese(line.Text) && FindSameLine(others, line) is { } other
                    ? line with { Text = other.Text }
                    : line);
        }

        var text = new StringBuilder();
        foreach (var line in lines)
        {
            if (text.Length > 0)
                text.Append(line.StartsParagraph ? "\r\n\r\n" : "\r\n");
            text.Append(line.Text);
        }
        return text.ToString();
    }

    /// <summary>Đo chiều cao các dòng chữ để chọn mức phóng to hoặc thu nhỏ.</summary>
    private static double ChooseZoom(TesseractEngine engine, Bitmap image, Tone tone)
    {
        // Ảnh quá lớn thì phải thu nhỏ để không tốn quá nhiều bộ nhớ và thời gian.
        double largest = Math.Min(MaxZoom, Math.Sqrt(MaxPixels / ((double)image.Width * image.Height)));
        double measured = Math.Min(1, largest);

        var heights = new List<int>();
        using (var pix = ToPix(image, measured, tone))
        using (var page = engine.Process(pix, PageSegMode.Auto))
        using (var layout = page.AnalyseLayout())
        {
            if (layout is not null)
            {
                layout.Begin();
                do
                {
                    if (layout.TryGetBoundingBox(PageIteratorLevel.TextLine, out var box) && box.Height > 4)
                        heights.Add(box.Height);
                }
                while (layout.Next(PageIteratorLevel.TextLine));
            }
        }

        if (heights.Count == 0)
            return Math.Min(DefaultZoom, largest);
        heights.Sort();
        double zoom = TargetLineHeight * measured / heights[heights.Count / 2];
        return Math.Min(Math.Clamp(zoom, MinZoom, MaxZoom), largest);
    }

    private static List<TextLine> ReadLines(TesseractEngine engine, Pix pix)
    {
        var lines = new List<TextLine>();
        using var page = engine.Process(pix, PageSegMode.Auto);
        using var result = page.GetIterator();
        if (result is null)
            return lines;

        result.Begin();
        do
        {
            bool startsParagraph = result.IsAtBeginningOf(PageIteratorLevel.Para);
            string text = result.GetText(PageIteratorLevel.TextLine)?.Trim() ?? "";
            if (text.Length > 0 && result.TryGetBoundingBox(PageIteratorLevel.TextLine, out var box))
                lines.Add(new TextLine(text, new Rectangle(box.X1, box.Y1, box.Width, box.Height), startsParagraph));
        }
        while (result.Next(PageIteratorLevel.TextLine));
        return lines;
    }

    /// <summary>Tìm cùng một dòng trong lần đọc thứ hai, dựa vào vị trí trên ảnh.</summary>
    private static TextLine? FindSameLine(List<TextLine> lines, TextLine target)
    {
        foreach (var line in lines)
        {
            var common = Rectangle.Intersect(line.Box, target.Box);
            var all = Rectangle.Union(line.Box, target.Box);
            if (!common.IsEmpty && (double)common.Width * common.Height > 0.6 * all.Width * all.Height)
                return line;
        }
        return null;
    }

    private static bool IsVietnamese(string text)
    {
        var words = text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)
            .Where(word => word.Any(char.IsLetter)).ToList();
        return words.Count > 0 && words.Count(HasAccent) >= MinAccentedWords * words.Count;
    }

    private static bool HasAccent(string word) =>
        word.Contains('đ') || word.Contains('Đ') || word.Normalize(NormalizationForm.FormD)
            .Any(c => CharUnicodeInfo.GetUnicodeCategory(c) == UnicodeCategory.NonSpacingMark);

    /// <summary>
    /// Đổi cỡ ảnh, chuyển sang chữ đen trên nền trắng và thêm lề trắng để đọc chính xác hơn.
    /// </summary>
    private static Pix ToPix(Bitmap image, double zoom, Tone tone)
    {
        const int margin = 20;
        int width = Math.Max(1, (int)(image.Width * zoom)), height = Math.Max(1, (int)(image.Height * zoom));

        float sign = tone.Invert ? -tone.Gain : tone.Gain, offset = tone.Invert ? tone.Gain : 0f;
        var gray = new ColorMatrix(
        [
            [0.299f * sign, 0.299f * sign, 0.299f * sign, 0, 0],
            [0.587f * sign, 0.587f * sign, 0.587f * sign, 0, 0],
            [0.114f * sign, 0.114f * sign, 0.114f * sign, 0, 0],
            [0, 0, 0, 1, 0],
            [offset, offset, offset, 0, 1],
        ]);

        using var result = new Bitmap(width + margin * 2, height + margin * 2, PixelFormat.Format24bppRgb);
        using (var g = Graphics.FromImage(result))
        using (var attributes = new ImageAttributes())
        {
            attributes.SetColorMatrix(gray);
            attributes.SetWrapMode(WrapMode.TileFlipXY);

            g.Clear(Color.White);
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.PixelOffsetMode = PixelOffsetMode.Half;
            g.DrawImage(image, new Rectangle(margin, margin, width, height),
                0, 0, image.Width, image.Height, GraphicsUnit.Pixel, attributes);
        }

        using var png = new MemoryStream();
        result.Save(png, ImageFormat.Png);
        return Pix.LoadFromMemory(png.ToArray());
    }

    /// <summary>
    /// Tìm độ sáng của nền để biết chữ sáng hay tối hơn nền, rồi tính mức chỉnh để
    /// nền thành màu trắng. Nếu nền còn xám (ví dụ chữ trắng trên nút màu) trong khi
    /// lề màu trắng, Tesseract có thể không thấy chữ nào.
    /// </summary>
    private static Tone FindTone(Bitmap image)
    {
        var levels = new List<double>();
        int stepX = Math.Max(1, image.Width / 150), stepY = Math.Max(1, image.Height / 150);
        for (int y = 0; y < image.Height; y += stepY)
        {
            for (int x = 0; x < image.Width; x += stepX)
            {
                var c = image.GetPixel(x, y);
                if (c.A >= 128)
                    levels.Add(0.299 * c.R + 0.587 * c.G + 0.114 * c.B);
            }
        }
        if (levels.Count == 0)
            return new Tone(false, 1);

        // Nền thường chiếm hơn nửa ảnh, nên độ sáng ở giữa dãy chính là độ sáng của nền.
        levels.Sort();
        double background = levels[levels.Count / 2];

        // Nền rất tối hoặc rất sáng thì biết ngay. Với nền màu, nếu trung bình sáng hơn
        // nền thì chữ sáng hơn nền.
        bool invert = background < 60 || (background <= 200 && levels.Average() > background);
        double target = invert ? 255 - background : background;
        return new Tone(invert, (float)(255 / Math.Clamp(target, 80, 255)));
    }
}
