using System.Globalization;
using System.Text;
using MiniHttpServer.ORM.Query;
using MyHttpServer.Models;

namespace MyHttpServer.Repositories;


/// <summary>
/// SQL чтения карточек: колонки, JOIN, ORDER BY. Всё про SQL в одном месте, репозиторий только выполняет готовый запрос.
/// WHERE строит общий WhereClauseBuilder.
/// </summary>
internal static class CardSql
{
    public const string Lang = "ru-RU";
    private const string FallbackLang = "en-EN";
    private const string ImagesTable = "card_images";

    private static string Json(string column, string alias)
        => $"COALESCE({alias}.\"{column}\" ->> '{Lang}', {alias}.\"{column}\" ->> '{FallbackLang}', '')";

    private static readonly Dictionary<string, string> ColumnExpr = new(StringComparer.OrdinalIgnoreCase)
    {
        [nameof(Card.Id)] = "c.\"id\"",
        [nameof(Card.Name)] = Json("title", "c"),
        [nameof(Card.Nation)] = "f.\"name\"",
        [nameof(Card.Rarity)] = "c.\"rarity\"::text",
        [nameof(Card.Type)] = "c.\"type\"::text",
        [nameof(Card.Kredits)] = "c.\"kredits\"",
        [nameof(Card.OperationCost)] = "c.\"operation_cost\"",
        [nameof(Card.Attack)] = "c.\"attack\"",
        [nameof(Card.Defense)] = "c.\"defense\"",
        [nameof(Card.Text)] = Json("text", "c"),
        [nameof(Card.SetName)] = Json("name", "s"),
        [nameof(Card.SetCode)] = "s.\"code\"",
    };

    private static readonly HashSet<string> CaseInsensitive = new(StringComparer.OrdinalIgnoreCase)
    {
        nameof(Card.Nation), nameof(Card.Type), nameof(Card.Rarity), nameof(Card.SetCode),
    };

    private const string Joins =
        "FROM \"cards\" c " +
        "LEFT JOIN \"factions\" f ON f.\"id\" = c.\"faction_id\" " +
        "LEFT JOIN \"sets\" s ON s.\"id\" = c.\"set_id\" ";

    public static BuiltQuery Select(QueryOptions options)
    {
        var sql = new StringBuilder("SELECT c.\"id\", ");
        sql.Append(Json("title", "c")).Append(" AS \"name\", ")
           .Append("f.\"name\" AS \"nation\", c.\"rarity\"::text AS \"rarity\", c.\"type\"::text AS \"type\", ")
           .Append("c.\"kredits\" AS \"kredits\", c.\"operation_cost\" AS \"operationcost\", ")
           .Append("c.\"attack\" AS \"attack\", c.\"defense\" AS \"defense\", ")
           .Append(Json("text", "c")).Append(" AS \"text\", ")
           .Append(Json("name", "s")).Append(" AS \"setname\", ")
           .Append("s.\"code\" AS \"setcode\", ")
           .Append("COALESCE(ci.image_b64, '') AS \"imageurl\" ")
           .Append(Joins)
           .Append($"LEFT JOIN LATERAL (SELECT image_b64 FROM \"{ImagesTable}\" WHERE card_id = c.\"id\" AND lang = '{Lang}' LIMIT 1) ci ON TRUE ");
        return Finish(sql, options);
    }

    /// <summary>Те же JOIN, но без картинки и текста: для таблицы в админке.</summary>
    public static BuiltQuery Summaries(QueryOptions options)
    {
        var sql = new StringBuilder("SELECT c.\"id\", ");
        sql.Append(Json("title", "c")).Append(" AS \"name\", ")
           .Append("f.\"name\" AS \"nation\", ")
           .Append(Json("name", "s")).Append(" AS \"setname\" ")
           .Append(Joins);
        return Finish(sql, options);
    }

    public static BuiltQuery Count(QueryOptions options)
    {
        var parameters = new List<KeyValuePair<string, object?>>();
        var sql = new StringBuilder("SELECT COUNT(*) AS \"count\" ").Append(Joins);
        WhereClauseBuilder.AppendWhere(sql, options, parameters, MapColumn, MapValue);
        return new BuiltQuery(sql.ToString(), parameters);
    }

    public static string SetNames =>
        $"SELECT DISTINCT {Json("name", "s")} AS \"name\" FROM \"sets\" s WHERE {Json("name", "s")} <> '' ORDER BY 1";

    private static BuiltQuery Finish(StringBuilder sql, QueryOptions options)
    {
        var parameters = new List<KeyValuePair<string, object?>>();
        WhereClauseBuilder.AppendWhere(sql, options, parameters, MapColumn, MapValue);

        if (options.OrderBy is not null && ColumnExpr.TryGetValue(options.OrderBy, out var order))
        {
            sql.Append(" ORDER BY ").Append(order).Append(options.Descending ? " DESC" : " ASC");
            if (!options.OrderBy.Equals(nameof(Card.Id), StringComparison.OrdinalIgnoreCase)) sql.Append(", c.\"id\"");
        }
        else
        {
            sql.Append(" ORDER BY c.\"card_id\", c.\"id\"");
        }

        if (options.Limit is { } limit) sql.Append(" LIMIT ").Append(limit.ToString(CultureInfo.InvariantCulture));
        if (options.Offset is { } offset) sql.Append(" OFFSET ").Append(offset.ToString(CultureInfo.InvariantCulture));
        return new BuiltQuery(sql.ToString(), parameters);
    }

    private static string MapColumn(string property)
    {
        if (!ColumnExpr.TryGetValue(property, out var expr))
            throw new ArgumentException($"Неизвестное поле фильтра '{property}'.");
        return CaseInsensitive.Contains(property) ? $"LOWER({expr})" : $"({expr})";
    }

    private static object? MapValue(object? value) => value switch
    {
        string text => text.ToLowerInvariant(),
        IEnumerable<string> texts => texts.Select(t => t.ToLowerInvariant()).ToArray(),
        _ => value
    };
}
