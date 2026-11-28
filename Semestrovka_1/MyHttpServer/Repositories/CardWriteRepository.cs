using System.Text.Json;
using MiniHttpServer.ORM.Interfaces;
using MyHttpServer.Framework.Handlers;
using MyHttpServer.Interfaces;
using MyHttpServer.Models;

namespace MyHttpServer.Repositories;

/// <summary>
/// Запись карточек. Все обращения к базе идут через IOrmContext (ни NpgsqlConnection, ни Setting здесь нет).
/// Нации берутся из таблицы factions, значения enum - из самой базы, id - из последовательности.
/// </summary>
public sealed class CardWriteRepository(IOrmContext orm, PgEnumLabels enums) : ICardWriteRepository
{
    private const string Lang = CardSql.Lang;
    

    public async Task<Card> AddAsync(Card entity, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(entity);
        var values = await ResolveAsync(entity, cancellationToken);
        
        var ids = await orm.QueryRawAsync<IdRow>("SELECT nextval('cards_id_seq') AS id", null, cancellationToken);
        var id = ids[0].Id;

        const string sql = """
            INSERT INTO cards (id, card_id, import_id, title, text, type, rarity, faction_id, set_id,
                               attack, defense, kredits, operation_cost)
            VALUES (@id, @card_id, @import_id, @title::jsonb, @text::jsonb, @type::card_type, @rarity::card_rarity,
                    @faction_id, @set_id, @attack, @defense, @kredits, @operation_cost)
            """;

        var parameters = Parameters(entity, values);
        parameters.Add(new("@id", id));
        parameters.Add(new("@card_id", $"{Slug(entity.Name, 45)}_{id}")); // card_id уникален и до 60 символов: слаг + id
        parameters.Add(new("@import_id", id.ToString()));                  // varchar(10) NOT NULL

        await orm.ExecuteRawAsync(sql, parameters, cancellationToken);
        entity.Id = id;
        return entity;
    }

    public async Task<bool> UpdateAsync(int id, Card entity, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(entity);
        var values = await ResolveAsync(entity, cancellationToken);
        
        const string sql = """
            UPDATE cards
            SET title = COALESCE(title, '{}'::jsonb) || @title::jsonb,
                text = COALESCE(text, '{}'::jsonb) || @text::jsonb,
                type = @type::card_type, rarity = @rarity::card_rarity,
                faction_id = @faction_id, set_id = @set_id,
                attack = @attack, defense = @defense, kredits = @kredits, operation_cost = @operation_cost
            WHERE id = @id
            """;

        var parameters = Parameters(entity, values);
        parameters.Add(new("@id", id));
        return await orm.ExecuteRawAsync(sql, parameters, cancellationToken) > 0;
    }

    public async Task<bool> DeleteAsync(int id, CancellationToken cancellationToken = default)
        => await orm.ExecuteRawAsync("DELETE FROM cards WHERE id = @id", [new("@id", id)], cancellationToken) > 0;

    private sealed record Resolved(string Type, string Rarity, int FactionId, int? SetId);

    private async Task<Resolved> ResolveAsync(Card card, CancellationToken ct)
    {
        var type = await enums.ResolveAsync("card_type", card.Type, ct);
        var rarity = await enums.ResolveAsync("card_rarity", card.Rarity, ct);

        var factions = await orm.QueryRawAsync<IdRow>(
            "SELECT id FROM factions WHERE LOWER(name) = LOWER(@name)", [new("@name", card.Nation?.Trim())], ct);
        if (factions.Count == 0) throw new ArgumentException($"Неизвестная нация: {card.Nation}");

        int? setId = null;
        if (!string.IsNullOrWhiteSpace(card.SetCode))
        {
            var sets = await orm.QueryRawAsync<IdRow>(
                "SELECT id FROM sets WHERE code = @code", [new("@code", card.SetCode.Trim())], ct);
            if (sets.Count == 0) throw new ArgumentException($"Неизвестный сет: {card.SetCode}");
            setId = sets[0].Id;
        }

        return new Resolved(type, rarity, factions[0].Id, setId);
    }
    public async Task SaveImageAsync(
        long cardId,
        UploadedFile image,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(image);

        const string sql = """
                           INSERT INTO card_images (card_id, lang, image_b64)
                           VALUES (@card_id, @lang, @image_b64)
                           ON CONFLICT (card_id, lang)
                           DO UPDATE SET image_b64 = EXCLUDED.image_b64
                           """;

        var imageBase64 = Convert.ToBase64String(image.Content);

        await orm.ExecuteRawAsync(
            sql,
            [
                new("@card_id", cardId),
                new("@lang", Lang),
                new("@image_b64", imageBase64)
            ],
            cancellationToken);
    }

    private static List<KeyValuePair<string, object?>> Parameters(Card card, Resolved v) =>
    [
        new("@title", JsonSerializer.Serialize(new Dictionary<string, string> { [Lang] = card.Name })),
        new("@text", JsonSerializer.Serialize(new Dictionary<string, string> { [Lang] = card.Text ?? string.Empty })),
        new("@type", v.Type),
        new("@rarity", v.Rarity),
        new("@faction_id", v.FactionId),
        new("@set_id", v.SetId),
        new("@attack", card.Attack),
        new("@defense", card.Defense),
        new("@kredits", card.Kredits),
        new("@operation_cost", card.OperationCost),
    ];
    

    private static string Slug(string name, int maxLength)
    {
        var slug = new string(name.Trim().ToLowerInvariant().Select(c => char.IsLetterOrDigit(c) ? c : '_').ToArray());
        return slug.Length <= maxLength ? slug : slug[..maxLength];
    }

    private sealed class IdRow { public int Id { get; set; } }
}
