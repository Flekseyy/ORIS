using System.Text;

namespace MyHttpServer.Services;

/// <summary>
/// Определяет формат картинки по её первым байтам (а не по расширению и не по Content-Type, которые присылает браузер
/// и которые можно подделать). Поддерживаются JPEG, PNG, WebP и AVIF.
/// </summary>
public static class ImageFormat
{
    /// <summary>Сколько символов base64 достаточно, чтобы определить формат (кратно 4, это 33 байта).</summary>
    private const int Base64PrefixLength = 44;

    public static string? DetectMime(ReadOnlySpan<byte> data)
    {
        if (data.Length >= 3 && data[0] == 0xFF && data[1] == 0xD8 && data[2] == 0xFF) return "image/jpeg";

        if (data.Length >= 8 && data[..8].SequenceEqual(new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A }))
            return "image/png";

        if (data.Length >= 12 && data[..4].SequenceEqual("RIFF"u8) && data.Slice(8, 4).SequenceEqual("WEBP"u8))
            return "image/webp";

        if (data.Length < 12 || !data.Slice(4, 4).SequenceEqual("ftyp"u8)) return null;
        var header = Encoding.ASCII.GetString(data[..Math.Min(data.Length, 32)]);
        if (header.Contains("avif", StringComparison.Ordinal) || header.Contains("avis", StringComparison.Ordinal))
            return "image/avif";

        return null;
    }
    
    public static string ToDataUrl(string? stored)
    {
        if (string.IsNullOrWhiteSpace(stored)) return string.Empty;
        if (stored.StartsWith("data:", StringComparison.OrdinalIgnoreCase)) return stored;

        var mime = DetectMimeFromBase64(stored) ?? "image/avif";
        return $"data:{mime};base64,{stored}";
    }

    private static string? DetectMimeFromBase64(string base64)
    {
        var prefix = base64.Length > Base64PrefixLength ? base64[..Base64PrefixLength] : base64;
        prefix = prefix[..(prefix.Length / 4 * 4)];
        try
        {
            return DetectMime(Convert.FromBase64String(prefix));
        }
        catch (FormatException)
        {
            return null;
        }
    }
}
