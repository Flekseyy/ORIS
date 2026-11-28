using System.Collections.Concurrent;
using MiniHttpServer.ORM.Interfaces;

namespace MyHttpServer.Repositories;

/// <summary>
/// Подбирает точное значение enum PostgreSQL по тому, что пришло из формы (регистр не важен).
/// Больше не нужно угадывать, строчные у вас значения card_type/card_rarity или с заглавной:
/// список берётся из самой базы (pg_enum) и кэшируется.
/// </summary>
public sealed class PgEnumLabels(IOrmContext orm)
{
    private readonly ConcurrentDictionary<string, string[]> _cache = new(StringComparer.OrdinalIgnoreCase);

    public async Task<string> ResolveAsync(string enumType, string? value, CancellationToken cancellationToken = default)
    {
        if (!_cache.TryGetValue(enumType, out var labels))
        {
            var rows = await orm.QueryRawAsync<LabelRow>(
                "SELECT e.enumlabel::text AS label FROM pg_enum e JOIN pg_type t ON t.oid = e.enumtypid " +
                "WHERE t.typname = @type ORDER BY e.enumsortorder",
                [new("@type", enumType)], cancellationToken);
            labels = rows.Select(r => r.Label).ToArray();
            if (labels.Length > 0) _cache[enumType] = labels;
        }

        var found = labels.FirstOrDefault(l => l.Equals(value?.Trim(), StringComparison.OrdinalIgnoreCase));
        return found ?? throw new ArgumentException(
            $"Недопустимое значение '{value}' для {enumType}. Допустимо: {string.Join(", ", labels)}");
    }

    private sealed class LabelRow { public string Label { get; set; } = string.Empty; }
}
