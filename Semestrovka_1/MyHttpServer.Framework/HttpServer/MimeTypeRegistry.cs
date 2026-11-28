using System.Collections.Concurrent;

namespace MyHttpServer.Framework.HttpServer;
/// <summary>
/// Устанавливает Content-Type ответа по расширению файла.
/// Делегирует работу MimeTypeRegistry - сам не содержит switch.
/// </summary>
public sealed class MimeTypeRegistry
{
    private readonly ConcurrentDictionary<string, string> _map = new(StringComparer.OrdinalIgnoreCase);

    public MimeTypeRegistry()
    {
        Register(".html", "text/html; charset=utf-8");
        Register(".htm", "text/html; charset=utf-8");
        Register(".css", "text/css; charset=utf-8");
        Register(".js", "text/javascript; charset=utf-8");
        Register(".json", "application/json; charset=utf-8");
        Register(".xml", "application/xml; charset=utf-8");
        Register(".txt", "text/plain; charset=utf-8");
        Register(".png", "image/png");
        Register(".jpg", "image/jpeg");
        Register(".jpeg", "image/jpeg");
        Register(".gif", "image/gif");
        Register(".svg", "image/svg+xml");
        Register(".ico", "image/x-icon");
        Register(".webp", "image/webp");
        Register(".avif", "image/avif");
        Register(".bmp", "image/bmp");
        Register(".woff", "font/woff");
        Register(".woff2", "font/woff2");
        Register(".ttf", "font/ttf");
        Register(".eot", "application/vnd.ms-fontobject");
        Register(".mp4", "video/mp4");
        Register(".webm", "video/webm");
        Register(".avi", "video/x-msvideo");
        Register(".mp3", "audio/mpeg");
        Register(".wav", "audio/wav");
        Register(".ogg", "audio/ogg");
        Register(".pdf", "application/pdf");
        Register(".zip", "application/zip");
        Register(".gz", "application/gzip");
    }

    /// <summary>Регистрирует MIME-тип для расширения. Расширение должно начинаться с точки.</summary>
    public void Register(string extension, string mimeType)
    {
        ArgumentNullException.ThrowIfNull(extension);
        ArgumentNullException.ThrowIfNull(mimeType);
        if (!extension.StartsWith('.')) extension = "." + extension;
        _map[extension] = mimeType;
    }

    /// <summary>Возвращает MIME-тип для файла или "application/octet-stream" если неизвестно.</summary>
    public string Resolve(FileInfo file)
    {
        ArgumentNullException.ThrowIfNull(file);
        return _map.TryGetValue(file.Extension, out var mime) ? mime : "application/octet-stream";
    }
}