namespace SnippingTool;

/// <summary>Tìm tên tiếng Việt gần nhất cho một màu bất kỳ.</summary>
internal static class ColorNames
{
    // Mỗi tên có vài màu mẫu. Muốn đổi hoặc thêm tên màu thì sửa hai bảng này.
    private static readonly (string Name, int[] Samples)[] Neutrals =
    [
        ("Đen", [0x000000, 0x1A1A1A]),
        ("Xám đậm", [0x2D2D2D, 0x404040, 0x5A5A5A]),
        ("Xám", [0x808080, 0x999999]),
        ("Xám nhạt", [0xBDBDBD, 0xD6D6D6]),
        ("Trắng", [0xF5F5F5, 0xFFFFFF]),
    ];

    private static readonly (string Name, int[] Samples)[] Table =
    [
        ("Đỏ", [0xFF0000, 0xE53935, 0xC62828]),
        ("Đỏ đậm", [0x8B0000, 0xA31515]),
        ("Đỏ đô", [0x800020, 0x5C0A1E]),
        ("San hô", [0xFF7F6A, 0xFA8072]),
        ("Hồng", [0xFF69B4, 0xF48FB1, 0xF06292]),
        ("Hồng nhạt", [0xFFC0CB, 0xF8BBD0, 0xFCE4EC]),
        ("Hồng đậm", [0xFF1493, 0xD81B60]),
        ("Hồng cánh sen", [0xFF00FF, 0xE040C8, 0xC71585]),

        ("Cam", [0xFFA500, 0xF57C00, 0xFF6D00]),
        ("Cam nhạt", [0xFFCC99, 0xFFB870, 0xFFE0C2]),
        ("Cam đậm", [0xCC5500, 0xD84A05]),
        ("Nâu", [0x8B4513, 0x795548, 0xA0522D, 0x644614, 0x876428]),
        ("Nâu đậm", [0x4E2A14, 0x3E2723]),
        ("Nâu nhạt", [0xBC8F6F, 0xC4A484]),
        ("Be", [0xE8D9B5, 0xD9C7A0, 0xF0E6D2]),
        ("Kem", [0xFFF8DC, 0xFFFDD0]),

        ("Vàng", [0xFFFF00, 0xFFC107, 0xFDD835]),
        ("Vàng nhạt", [0xFFF59D, 0xFFF9C4]),
        ("Vàng đậm", [0xC9A000, 0xB8860B]),

        ("Xanh nõn chuối", [0x9ACD32, 0xADFF2F, 0xC0E040]),
        ("Xanh ô liu", [0x808000, 0x6B6B00]),
        ("Xanh rêu", [0x556B2F, 0x4B5320]),
        ("Xanh lá", [0x00FF00, 0x00C853, 0x4CAF50, 0x2E8B3D, 0x73A573, 0x82A078]),
        ("Xanh lá nhạt", [0x90EE90, 0xA5D6A7, 0xC8E6C9, 0xD5E8D9, 0xE8F5E9, 0x96AA7D]),
        ("Xanh lá đậm", [0x006400, 0x1B5E20, 0x0B3D1A]),

        ("Xanh ngọc", [0x00FFFF, 0x40E0D0, 0x00CED1, 0x1ABC9C]),
        ("Xanh ngọc nhạt", [0xAFEEEE, 0xB2EBF2, 0xE0F7FA]),
        ("Xanh cổ vịt", [0x008080, 0x00695C, 0x004D4D]),

        ("Xanh da trời", [0x87CEEB, 0x64B5F6, 0x4FC3F7, 0x87A0C8]),
        ("Xanh dương", [0x0000FF, 0x2196F3, 0x1E66F5, 0x3B5BDB]),
        ("Xanh dương nhạt", [0xADD8E6, 0xBBDEFB, 0xD6E9FB, 0xE3F2FD]),
        ("Xanh dương đậm", [0x0D47A1, 0x00008B, 0x1A3A7A]),
        ("Xanh navy", [0x000080, 0x001F3F, 0x0B1A38]),
        ("Xanh xám", [0x708090, 0x607D8B]),
        ("Xanh xám nhạt", [0xB0BEC5, 0xCFD8DC]),
        ("Xanh xám đậm", [0x455A64, 0x37474F, 0x263238]),

        ("Xanh tím", [0x5C5CE6, 0x6A5ACD]),
        ("Tím", [0x800080, 0x8E24AA, 0x7E57C2, 0x825582, 0x906090, 0x6B3F72]),
        ("Tím nhạt", [0xCE93D8, 0xB39DDB, 0xD1C4E9, 0xE6E6FA, 0xF3E5F5]),
        ("Tím đậm", [0x4B0082, 0x4A148C, 0x2E0854, 0x4B2E52]),
    ];

    private static readonly (string Name, (double L, double A, double B) Lab)[] NeutralSamples = ToSamples(Neutrals);

    // Thêm cả bảng màu vẽ, để tên màu ở hai nơi luôn giống nhau.
    private static readonly (string Name, (double L, double A, double B) Lab)[] AllSamples =
    [
        .. Theme.Palette.Select(entry => (entry.Name, ToOklab(entry.Color))),
        .. NeutralSamples,
        .. ToSamples(Table),
    ];

    public static string Find(Color color)
    {
        var (l, a, b) = ToOklab(color);

        // Màu gần như không có sắc thì chỉ chọn giữa đen, xám và trắng.
        var samples = a * a + b * b < 0.0001 ? NeutralSamples : AllSamples;
        return samples.MinBy(sample =>
        {
            // Sắc màu quan trọng hơn độ sáng khi gọi tên, nên được tính nặng hơn.
            double dl = sample.Lab.L - l, da = sample.Lab.A - a, db = sample.Lab.B - b;
            return dl * dl + 4 * (da * da + db * db);
        }).Name;
    }

    private static (string Name, (double L, double A, double B) Lab)[] ToSamples((string Name, int[] Samples)[] table) =>
    [
        .. table.SelectMany(entry => entry.Samples.Select(rgb =>
            (entry.Name, ToOklab(Color.FromArgb((rgb >> 16) & 255, (rgb >> 8) & 255, rgb & 255))))),
    ];

    /// <summary>Đổi sang hệ màu OKLab, trong đó khoảng cách giữa hai màu gần với cảm nhận của mắt.</summary>
    private static (double L, double A, double B) ToOklab(Color color)
    {
        double r = Linear(color.R), g = Linear(color.G), b = Linear(color.B);
        double l = Math.Cbrt(0.4122214708 * r + 0.5363325363 * g + 0.0514459929 * b);
        double m = Math.Cbrt(0.2119034982 * r + 0.6806995451 * g + 0.1073969566 * b);
        double s = Math.Cbrt(0.0883024619 * r + 0.2817188376 * g + 0.6299787005 * b);
        return (
            0.2104542553 * l + 0.7936177850 * m - 0.0040720468 * s,
            1.9779984951 * l - 2.4285922050 * m + 0.4505937099 * s,
            0.0259040371 * l + 0.7827717662 * m - 0.8086757660 * s);

        static double Linear(byte channel)
        {
            double c = channel / 255.0;
            return c <= 0.04045 ? c / 12.92 : Math.Pow((c + 0.055) / 1.055, 2.4);
        }
    }
}
