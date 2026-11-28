using MyHttpServer.Models;

namespace MyHttpServer.Interfaces;

public interface ICardValidator
{
    /// <summary>
    /// Проверяет карточку и приводит справочные поля к каноническому виду.
    /// Возвращает текст ошибки или null при успехе
    /// </summary>
    string? Validate(Card card);
}