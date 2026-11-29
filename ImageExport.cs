using System.Drawing.Imaging;
using System.Runtime.InteropServices;

namespace SnippingTool;

/// <summary>Sao chép ảnh vào clipboard và lưu ảnh ra file.</summary>
internal static class ImageExport
{
    /// <summary>
    /// Sao chép ảnh. Hầu hết app dán được ảnh thường, còn PNG giữ được nền trong suốt
    /// khi vẽ tự do. Trả về false nếu app khác đang giữ clipboard hoặc không đủ bộ nhớ.
    /// </summary>
    public static bool TryCopy(Bitmap image)
    {
        using var flat = Flatten(image);
        using var png = new MemoryStream();
        image.Save(png, ImageFormat.Png);
        return NativeClipboard.TrySetImage(flat, png);
    }

    public static bool TryCopyText(string text)
    {
        try
        {
            Clipboard.SetDataObject(text, copy: true, retryTimes: 10, retryDelay: 50);
            return true;
        }
        catch (ExternalException)
        {
            return false;
        }
    }

    /// <summary>Hỏi nơi lưu rồi lưu ảnh. Trả về đường dẫn, hoặc null nếu chưa lưu được.</summary>
    public static string? SaveWithDialog(IWin32Window owner, Bitmap image)
    {
        using var dialog = new SaveFileDialog
        {
            Title = "Lưu ảnh chụp",
            Filter = "Ảnh PNG (*.png)|*.png|Ảnh JPG (*.jpg)|*.jpg",
            DefaultExt = "png",
            AddExtension = true,
            OverwritePrompt = true,
            InitialDirectory = Environment.GetFolderPath(Environment.SpecialFolder.MyPictures),
            FileName = $"Chup_{DateTime.Now:yyyy-MM-dd_HHmmss}",
        };
        if (dialog.ShowDialog(owner) != DialogResult.OK)
            return null;

        try
        {
            Save(image, dialog.FileName);
            return dialog.FileName;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ExternalException)
        {
            MessageBox.Show(owner, $"Không lưu được ảnh: {ex.Message}", AppInfo.Name,
                MessageBoxButtons.OK, MessageBoxIcon.Error);
            return null;
        }
    }

    public static void Save(Bitmap image, string path)
    {
        string extension = Path.GetExtension(path).ToLowerInvariant();
        if (extension is not (".jpg" or ".jpeg"))
        {
            image.Save(path, ImageFormat.Png);
            return;
        }

        // JPG không có nền trong suốt nên phải thêm nền trắng.
        using var flat = Flatten(image);
        using var options = new EncoderParameters(1);
        options.Param[0] = new EncoderParameter(Encoder.Quality, 92L);
        var encoder = ImageCodecInfo.GetImageEncoders().First(c => c.FormatID == ImageFormat.Jpeg.Guid);
        flat.Save(path, encoder, options);
    }

    /// <summary>Tạo bản sao có nền trắng thay cho phần trong suốt.</summary>
    public static Bitmap Flatten(Bitmap image)
    {
        var flat = new Bitmap(image.Width, image.Height, PixelFormat.Format24bppRgb);
        using var g = Graphics.FromImage(flat);
        g.Clear(Color.White);
        g.DrawImage(image, new Rectangle(Point.Empty, image.Size), new Rectangle(Point.Empty, image.Size), GraphicsUnit.Pixel);
        return flat;
    }
}
