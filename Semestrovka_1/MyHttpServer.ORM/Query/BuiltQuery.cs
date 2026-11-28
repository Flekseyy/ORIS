namespace MiniHttpServer.ORM.Query;

/// <summary>Готовый SQL и значения его параметров </summary>
public sealed record BuiltQuery(string Sql, IReadOnlyList<KeyValuePair<string, object?>> Parameters);
