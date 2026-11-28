using System.Text.RegularExpressions;

namespace MiniHttpServer.ORM.Query;


/// <summary>Проверка и экранирование имён таблиц и колонок: единственное место, где имя попадает в SQL-текст</summary>
public static partial class SqlIdentifier
{
    /// <summary>Проверяет имя и возвращает его в кавычках в нижнем регистре (так таблицы и колонки создаются в SQL-скриптах)</summary>
    public static string Quote(string identifier)
    {
        if (string.IsNullOrWhiteSpace(identifier) || !IdentifierRegex().IsMatch(identifier))
        {
            throw new ArgumentException("Недопустимое имя SQL-идентификатора.", nameof(identifier));
        }

        return $"\"{identifier.ToLowerInvariant()}\"";
    }

    [GeneratedRegex(@"^[A-Za-z_][A-Za-z0-9_]*$")]
    private static partial Regex IdentifierRegex();
}
