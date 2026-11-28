using MiniHttpServer.ORM.Setting;

namespace MiniHttpServer.ORM.Query;

/// <summary>Описание запроса: условия , сортировка и страница. Колонки называются как свойства сущности</summary>
public sealed class QueryOptions
{
    private const int MaxPage = 1_000_000;
    private const int MaxPageSize = 1100;
    
    private readonly List<IReadOnlyList<Condition>> _groups = [];

    public IReadOnlyList<IReadOnlyList<Condition>> Groups => _groups;
    public IEnumerable<Condition> Conditions => _groups.SelectMany(g => g);
    public string? OrderBy { get; private set; }
    public bool Descending { get; private set; }
    public int? Limit { get; private set; }
    public int? Offset { get; private set; }

    public QueryOptions Where(string column, FilterOperator op, object? value)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(column);
        _groups.Add([new Condition(column, op, value)]);
        return this;
    }

    /// <summary>Подходит запись, удовлетворяющая хотя бы одному из условий (OR); сама группа соединяется с остальными через AND.</summary>
    public QueryOptions WhereAny(params Condition[] alternatives)
    {
        ArgumentNullException.ThrowIfNull(alternatives);
        if (alternatives.Length == 0) throw new ArgumentException("Нужно хотя бы одно условие.", nameof(alternatives));

        _groups.Add(alternatives.ToArray());
        return this;
    }

    public QueryOptions Sort(string column, bool descending = false)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(column);
        OrderBy = column;
        Descending = descending;
        return this;
    }

    /// <summary>Постраничная выборка; страницы нумеруются с 1.</summary>
    public QueryOptions Page(int page, int pageSize)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(page, 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(page, MaxPage);
        ArgumentOutOfRangeException.ThrowIfLessThan(pageSize, 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(pageSize, MaxPageSize);

        Limit = pageSize;
        Offset = (page - 1) * pageSize;
        return this;
    }
}