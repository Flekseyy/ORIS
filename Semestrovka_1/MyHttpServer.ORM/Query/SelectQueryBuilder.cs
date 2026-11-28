using System.Globalization;
using System.Text;
using MiniHttpServer.ORM.Setting;

namespace MiniHttpServer.ORM.Query;

/// <summary>Строит SELECT по QueryOptions. Не обращается к базе, поэтому тестируется без PostgreSQL</summary>
public static class SelectQueryBuilder
{
    private const string IdColumn = "\"id\"";

    public static BuiltQuery BuildSelect(string tableName, QueryOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        var sql = new StringBuilder($"SELECT * FROM {SqlIdentifier.Quote(tableName)}");
        var parameters = new List<KeyValuePair<string, object?>>();
        WhereClauseBuilder.AppendWhere(sql, options, parameters, SqlIdentifier.Quote);

        if (options.OrderBy is not null)
        {
            var column = SqlIdentifier.Quote(options.OrderBy);
            sql.Append(" ORDER BY ").Append(column).Append(options.Descending ? " DESC" : " ASC");
            if (column != IdColumn) sql.Append(", ").Append(IdColumn);
        }
        else if (options.Limit is not null)
        {
            sql.Append(" ORDER BY ").Append(IdColumn);
        }

        if (options.Limit is { } limit) sql.Append(" LIMIT ").Append(limit.ToString(CultureInfo.InvariantCulture));
        if (options.Offset is { } offset) sql.Append(" OFFSET ").Append(offset.ToString(CultureInfo.InvariantCulture));
        return new BuiltQuery(sql.ToString(), parameters);
    }

    /// <summary>Считает записи по условиям; сортировка и страница игнорируются</summary>
    public static BuiltQuery BuildCount(string tableName, QueryOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        var sql = new StringBuilder($"SELECT COUNT(*) FROM {SqlIdentifier.Quote(tableName)}");
        var parameters = new List<KeyValuePair<string, object?>>();
        WhereClauseBuilder.AppendWhere(sql, options, parameters, SqlIdentifier.Quote);
        return new BuiltQuery(sql.ToString(), parameters);
    }
}