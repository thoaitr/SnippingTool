using System.Drawing.Imaging;
using System.Runtime.InteropServices;

namespace SnippingTool;

/// <summary>
/// Đưa ảnh vào clipboard bằng hàm của Windows. Cách của WinForms để lại một ảnh trong
/// bộ nhớ sau mỗi lần sao chép. Ở đây, vùng nhớ được giao hẳn cho Windows quản lý, nên
/// app không giữ lại gì và vẫn dán được ảnh sau khi thoát app.
/// </summary>
internal static class NativeClipboard
{
    private const uint CF_DIB = 8;
    private const uint GMEM_MOVEABLE = 2;
    private const int HeaderSize = 40; // Kích thước của BITMAPINFOHEADER.

    // Windows yêu cầu clipboard phải thuộc về một cửa sổ.
    private static readonly NativeWindow Owner = new();

    /// <param name="flat">Ảnh 24 bit, không có phần trong suốt.</param>
    /// <param name="png">Ảnh PNG, giữ được nền trong suốt.</param>
    /// <returns>False nếu app khác đang giữ clipboard hoặc không đủ bộ nhớ.</returns>
    public static bool TrySetImage(Bitmap flat, MemoryStream png)
    {
        if (Owner.Handle == IntPtr.Zero)
            Owner.CreateHandle(new CreateParams { Parent = Native.HWND_MESSAGE });

        IntPtr dib = IntPtr.Zero, pngBlock = IntPtr.Zero;
        bool opened = false;
        try
        {
            dib = CreateDib(flat);
            pngBlock = CreatePng(png);
            if (dib == IntPtr.Zero)
                return false;

            // App khác có thể đang dùng clipboard trong chốc lát, nên thử lại vài lần.
            for (int attempt = 0; attempt < 10 && !opened; attempt++)
            {
                if (attempt > 0)
                    Thread.Sleep(50);
                opened = OpenClipboard(Owner.Handle);
            }
            if (!opened || !EmptyClipboard() || SetClipboardData(CF_DIB, dib) == IntPtr.Zero)
                return false;
            dib = IntPtr.Zero; // Từ đây Windows quản lý vùng nhớ này, app không được giải phóng nữa.

            uint pngFormat = (uint)DataFormats.GetFormat("PNG").Id;
            if (pngBlock != IntPtr.Zero && SetClipboardData(pngFormat, pngBlock) != IntPtr.Zero)
                pngBlock = IntPtr.Zero;
            return true;
        }
        finally
        {
            if (opened)
                CloseClipboard();
            if (dib != IntPtr.Zero)
                GlobalFree(dib);
            if (pngBlock != IntPtr.Zero)
                GlobalFree(pngBlock);
        }
    }

    /// <summary>Tạo ảnh DIB 24 bit, xếp các hàng từ dưới lên để app nào cũng đọc được.</summary>
    private static IntPtr CreateDib(Bitmap flat)
    {
        int width = flat.Width, height = flat.Height;
        int rowSize = (width * 3 + 3) / 4 * 4;
        long imageSize = (long)rowSize * height;

        return CreateBlock(HeaderSize + imageSize, target =>
        {
            for (int offset = 0; offset < HeaderSize; offset += 4)
                Marshal.WriteInt32(target, offset, 0);
            Marshal.WriteInt32(target, 0, HeaderSize);
            Marshal.WriteInt32(target, 4, width);
            Marshal.WriteInt32(target, 8, height);
            Marshal.WriteInt16(target, 12, 1);   // Số lớp màu, luôn là 1.
            Marshal.WriteInt16(target, 14, 24);  // Số bit của mỗi pixel.
            Marshal.WriteInt32(target, 20, (int)imageSize);

            var source = flat.LockBits(new Rectangle(0, 0, width, height), ImageLockMode.ReadOnly, PixelFormat.Format24bppRgb);
            try
            {
                for (int y = 0; y < height; y++)
                {
                    CopyMemory(
                        target + (nint)(HeaderSize + (long)rowSize * (height - 1 - y)),
                        source.Scan0 + (nint)((long)source.Stride * y),
                        (nuint)rowSize);
                }
            }
            finally
            {
                flat.UnlockBits(source);
            }
        });
    }

    private static IntPtr CreatePng(MemoryStream png) =>
        CreateBlock(png.Length, target => Marshal.Copy(png.GetBuffer(), 0, target, (int)png.Length));

    /// <summary>Xin Windows một vùng nhớ rồi ghi dữ liệu vào. Trả về 0 nếu không đủ bộ nhớ.</summary>
    private static IntPtr CreateBlock(long size, Action<IntPtr> write)
    {
        IntPtr block = GlobalAlloc(GMEM_MOVEABLE, (nuint)size);
        if (block == IntPtr.Zero)
            return IntPtr.Zero;

        IntPtr target = GlobalLock(block);
        if (target == IntPtr.Zero)
        {
            GlobalFree(block);
            return IntPtr.Zero;
        }

        try
        {
            write(target);
        }
        catch
        {
            GlobalUnlock(block);
            GlobalFree(block);
            throw;
        }
        GlobalUnlock(block);
        return block;
    }

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool OpenClipboard(IntPtr owner);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool CloseClipboard();

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool EmptyClipboard();

    [DllImport("user32.dll", SetLastError = true)]
    private static extern IntPtr SetClipboardData(uint format, IntPtr data);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern IntPtr GlobalAlloc(uint flags, nuint size);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern IntPtr GlobalLock(IntPtr block);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool GlobalUnlock(IntPtr block);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern IntPtr GlobalFree(IntPtr block);

    [DllImport("kernel32.dll", EntryPoint = "RtlMoveMemory")]
    private static extern void CopyMemory(IntPtr target, IntPtr source, nuint size);
}
