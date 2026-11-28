using MiniHttpServer.ORM.Interfaces;
using MiniHttpServer.ORM.Query;
using MiniHttpServer.ORM.Repositories;
using MiniHttpServer.ORM.Setting;
using MyHttpServer.DTO_S;
using MyHttpServer.Interfaces;
using MyHttpServer.Models;

namespace MyHttpServer.Repositories;

/// <summary>Чтение карточек через специализированные SQL-проекции.</summary>
public sealed class CardReadRepository(IOrmContext orm) : ReadOnlyRepository<Card>(orm, "cards"), ICardReadRepository
{
    private static readonly Dictionary<string, string> SortColumns = new(StringComparer.OrdinalIgnoreCase)
    {
        ["name"] = nameof(Card.Name),
        ["kredits"] = nameof(Card.Kredits),
        ["operationcost"] = nameof(Card.OperationCost),
        ["attack"] = nameof(Card.Attack),
        ["defense"] = nameof(Card.Defense),
    };

    public override Task<IReadOnlyList<Card>> GetAllAsync(CancellationToken cancellationToken = default)
        => FindAsync(new QueryOptions(), cancellationToken);

    public override async Task<Card?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        var list = await FindAsync(new QueryOptions().Where(nameof(Card.Id), FilterOperator.Equal, id), cancellationToken);
        return list.Count == 0 ? null : list[0];
    }

    public override Task<IReadOnlyList<Card>> FindAsync(QueryOptions options, CancellationToken cancellationToken = default)
    {
        var query = CardSql.Select(options);
        return Orm.QueryRawAsync<Card>(query.Sql, query.Parameters, cancellationToken);
    }

    public override async Task<int> CountAsync(QueryOptions? options = null, CancellationToken cancellationToken = default)
    {
        var query = CardSql.Count(options ?? new QueryOptions());
        var rows = await Orm.QueryRawAsync<CountRow>(query.Sql, query.Parameters, cancellationToken);
        return rows.Count > 0 ? rows[0].Count : 0;
    }

    public async Task<PagedResult<Card>> SearchAsync(CardFilter filter, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(filter);
        var options = BuildQuery(filter);
        var total = await CountAsync(options, cancellationToken);
        options.Page(filter.Page, filter.PageSize);
        var items = await FindAsync(options, cancellationToken);
        return new PagedResult<Card>(items, total, filter.Page, filter.PageSize);
    }

    public async Task<IReadOnlyList<CardSummaryDto>> GetSummariesAsync(CancellationToken cancellationToken = default)
    {
        var query = CardSql.Summaries(new QueryOptions());
        return await Orm.QueryRawAsync<CardSummaryDto>(query.Sql, query.Parameters, cancellationToken);
    }

    public async Task<IReadOnlyList<string>> GetSetsAsync(CancellationToken cancellationToken = default)
        => (await Orm.QueryRawAsync<NameRow>(CardSql.SetNames, null, cancellationToken))
            .Select(row => row.Name)
            .ToList();

    public async Task<IReadOnlyList<string>> GetSetCodesAsync(CancellationToken cancellationToken = default)
        => (await Orm.QueryRawAsync<CodeRow>("SELECT code FROM sets ORDER BY id", null, cancellationToken))
            .Select(row => row.Code)
            .ToList();

    private static QueryOptions BuildQuery(CardFilter filter)
    {
        var query = new QueryOptions();

        if (filter.Search.Length > 0)
        {
            query.WhereAny(
                new Condition(nameof(Card.Name), FilterOperator.Contains, filter.Search),
                new Condition(nameof(Card.Text), FilterOperator.Contains, filter.Search));
        }

        if (filter.Nations.Count > 0)
            query.Where(nameof(Card.Nation), FilterOperator.In, filter.Nations);
        if (filter.Types.Count > 0)
            query.Where(nameof(Card.Type), FilterOperator.In, filter.Types);
        if (filter.Rarities.Count > 0)
            query.Where(nameof(Card.Rarity), FilterOperator.In, filter.Rarities);

        if (filter.Kredits.Count > 0)
        {
            var alternatives = new List<Condition>();
            var exactValues = filter.Kredits.Where(value => value < CardCatalog.MaxKredits).ToArray();

            if (exactValues.Length > 0)
                alternatives.Add(new Condition(nameof(Card.Kredits), FilterOperator.In, exactValues));
            if (filter.Kredits.Contains(CardCatalog.MaxKredits))
                alternatives.Add(new Condition(nameof(Card.Kredits), FilterOperator.GreaterOrEqual, CardCatalog.MaxKredits));

            query.WhereAny(alternatives.ToArray());
        }

        if (filter.CardSet.Length > 0)
            query.Where(nameof(Card.SetCode), FilterOperator.Equal, filter.CardSet);
        if (SortColumns.TryGetValue(filter.Sort, out var column))
            query.Sort(column, filter.Descending);

        return query;
    }

    private sealed class CountRow { public int Count { get; set; } }
    private sealed class NameRow { public string Name { get; set; } = string.Empty; }
    private sealed class CodeRow { public string Code { get; set; } = string.Empty; }
}
