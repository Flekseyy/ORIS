namespace MyHttpServer.Framework.Handlers;

/// <summary>
/// Ошибка преобразования входных HTTP-данных в параметры действия контроллера.
/// Отличается от ошибки приложения: для неё клиент получает HTTP 400.
/// </summary>
public sealed class RequestBindingException(string message) : Exception(message);
