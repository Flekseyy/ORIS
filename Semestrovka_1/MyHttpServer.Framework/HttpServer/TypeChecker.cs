
using System.Net;

namespace MyHttpServer.Framework.HttpServer;

/// <summary>
/// Реестр MIME-типов по расширению файла.
/// Регистрируется один раз при старте, потом только читается.
/// Позволяет добавлять новые типы без правки кода (OCP).
/// </summary>
/// using System.Net;

public static class TypeChecker
{
    /// <summary>Общий реестр. Один на всё приложение, потокобезопасный</summary>
    private static MimeTypeRegistry Registry { get; } = new();

    public static void CheckMimeType(HttpListenerResponse response, FileInfo fileInfo)
    {
        response.ContentType = Registry.Resolve(fileInfo);
    }
}
