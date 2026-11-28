using MyHttpServer.Framework.Handlers;

namespace MyHttpServer.Interfaces;

/// <summary>Проверяет загруженное изображение на сервере (клиентской проверке в admin.js доверять нельзя).</summary>
public interface IImageValidator
{
    /// <summary>Возвращает текст ошибки или null, если файл можно сохранять.</summary>
    string? Validate(UploadedFile? image);
}
