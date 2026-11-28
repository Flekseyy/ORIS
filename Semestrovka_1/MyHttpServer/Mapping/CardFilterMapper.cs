using System.Globalization;
using MyHttpServer.DTO_S;
using MyHttpServer.Models;

namespace MyHttpServer.Mapping;

/// <summary>Преобразует необработанные HTTP-параметры поиска во внутренний CardFilter.</summary>
public static class CardFilterMapper
{
    public static CardFilter ToFilter(CardSearchQuery query)
    {
        ArgumentNullException.ThrowIfNull(query);

        return new CardFilter
        {
            Search = query.Search?.Trim() ?? string.Empty,
            Nations = PickKnown(query.Nations, CardCatalog.Nations),
            Types = PickKnown(query.Types, CardCatalog.Types),
            Rarities = PickKnown(query.Rarities, CardCatalog.Rarities),
            Kredits = ParseKredits(query.Kredits),
            CardSet = query.Set?.Trim() ?? string.Empty,
            IncludeSpawnable = query.IncludeSpawnable,
            IncludeReserved = query.IncludeReserved,
            Sort = query.Sort?.Trim() ?? string.Empty,
            Descending = query.Desc,
            Page = Math.Max(1, query.Page),
            PageSize = Math.Clamp(query.PageSize, 1, CardFilter.MaxPageSize)
        };
    }

    private static string[] Split(string? csv)
        => csv?.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries) ?? [];

    private static string[] PickKnown(string? csv, IReadOnlyList<string> allowed)
        => Split(csv)
            .Select(value => CardCatalog.Canonical(allowed, value))
            .OfType<string>()
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();

    private static int[] ParseKredits(string? csv)
        => Split(csv)
            .Select(value => int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out var number)
                ? number
                : -1)
            .Where(number => number is >= 0 and <= CardCatalog.MaxKredits)
            .Distinct()
            .Order()
            .ToArray();
}
