using System.Collections;
using System.Globalization;
using System.Text;
using MiniHttpServer.ORM.Setting;

namespace MiniHttpServer.ORM.Query;

/// <summary>
/// Общий построитель WHERE-части SQL-запроса.
/// Используется и в SelectQueryBuilder (для простых имён колонок),
/// и в CardRepository (для сложных SQL-выражений с JOIN и маппингом).
/// </summary>
public static class WhereClauseBuilder
{
    /// <summary>
    /// Строит WHERE-часть запроса и добавляет параметры в список parameters.
    /// Если условий нет - ничего не добавляет.
    /// </summary>
    /// <param name="sql">StringBuilder, в который добавляется WHERE-часть.</param>
    /// <param name="options">QueryOptions с условиями.</param>
    /// <param name="parameters">Список параметров, в который добавляются новые параметры.</param>
    /// <param name="columnMapper">Функция, превращающая имя свойства в SQL-выражение (например, SqlIdentifier.Quote или маппинг CardRepository).</param>
    /// <param name="valueMapper">Опциональная функция для преобразования значений (например, ToLower для case-insensitive).</param>
    public static void AppendWhere(
        StringBuilder sql,
        QueryOptions options,
        List<KeyValuePair<string, object?>> parameters,
        Func<string, string> columnMapper,
        Func<object?, object?>? valueMapper = null)
    {
        if (options.Groups.Count == 0) return;

        sql.Append("WHERE ");
        for (var g = 0; g < options.Groups.Count; g++)
        {
            var group = options.Groups[g];
            var needsBrackets = group.Count > 1;
            if (g > 0) sql.Append(" AND ");
            if (needsBrackets) sql.Append('(');
            for (var i = 0; i < group.Count; i++)
            {
                if (i > 0) sql.Append(" OR ");
                AppendCondition(sql, group[i], parameters, columnMapper, valueMapper);
            }
            if (needsBrackets) sql.Append(')');
        }
    }

    private static void AppendCondition(
        StringBuilder sql,
        Condition condition,
        List<KeyValuePair<string, object?>> parameters,
        Func<string, string> columnMapper,
        Func<object?, object?>? valueMapper)
    {
        var column = columnMapper(condition.Column);

        if (condition.Value is null)
        {
            sql.Append(column).Append(condition.Operator switch
            {
                FilterOperator.Equal => " IS NULL",
                FilterOperator.NotEqual => " IS NOT NULL",
                _ => throw new ArgumentException(
                    $"Значение null допустимо только для Equal и NotEqual (колонка {condition.Column}).")
            });
            return;
        }

        object? value = valueMapper is not null ? valueMapper(condition.Value) : condition.Value;

        if (condition.Operator == FilterOperator.In)
        {
            var sequence = value as IEnumerable;
            if (value is string || sequence is null)
                throw new ArgumentException($"Для In нужен набор значений (колонка {condition.Column}).");

            var items = sequence.Cast<object?>().ToArray();
            if (items.Any(item => item is null))
                throw new ArgumentException($"В наборе In не должно быть null (колонка {condition.Column}).");
            if (items.Length == 0) { sql.Append("FALSE"); return; }

            var typed = Array.CreateInstance(items[0]!.GetType(), items.Length);
            for (var i = 0; i < items.Length; i++) typed.SetValue(items[i], i);

            var arrayName = $"@p{parameters.Count}";
            sql.Append(column).Append(" = ANY(").Append(arrayName).Append(')');
            parameters.Add(new KeyValuePair<string, object?>(arrayName, typed));
            return;
        }

        var name = $"@p{parameters.Count}";
        switch (condition.Operator)
        {
            case FilterOperator.Contains:
                sql.Append(column).Append(" ILIKE ").Append(name);
                value = "%" + EscapeLike(value) + "%";
                break;
            case FilterOperator.StartsWith:
                sql.Append(column).Append(" ILIKE ").Append(name);
                value = EscapeLike(value) + "%";
                break;
            default:
                sql.Append(column).Append(' ').Append(Symbol(condition.Operator)).Append(' ').Append(name);
                break;
        }
        parameters.Add(new KeyValuePair<string, object?>(name, value));
    }

    private static string Symbol(FilterOperator op) => op switch
    {
        FilterOperator.Equal => "=",
        FilterOperator.NotEqual => "<>",
        FilterOperator.Greater => ">",
        FilterOperator.GreaterOrEqual => ">=",
        FilterOperator.Less => "<",
        FilterOperator.LessOrEqual => "<=",
        _ => throw new ArgumentOutOfRangeException(nameof(op), op, "Неизвестный оператор.")
    };

    /// <summary>Экранирует служебные символы LIKE (\ % _), чтобы пользователь искал их как обычный текст.</summary>
    public static string EscapeLike(object? value)
        => (Convert.ToString(value, CultureInfo.InvariantCulture) ?? string.Empty)
            .Replace("\\", "\\\\")
            .Replace("%", "\\%")
            .Replace("_", "\\_");
}