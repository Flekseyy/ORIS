using System.Text.Json;
using RedDragonGame.Core.Enum_s;
using RedDragonGame.Core.Record_s;

namespace RedDragonGame.Core.Tavern;

/// <summary>Каталог карт</summary>
public sealed class CardCatalog(IReadOnlyList<CardDefinition> cards, IReadOnlyList<DrinkDefinition> drinks,
    IReadOnlyDictionary<CharacterId, CharacterInfo>? characters = null)
{
    public IReadOnlyList<CardDefinition> Cards { get; } = cards;
    public IReadOnlyList<DrinkDefinition> Drinks { get; } = drinks;
    public IReadOnlyDictionary<CharacterId, CharacterInfo> Characters { get; } = characters ?? DefaultCharacters();

    public int DeckSize(CharacterId c) => Cards.Where(x => x.Character == c).Sum(x => x.Copies);
    public int DrinkDeckSize => Drinks.Sum(x => x.Copies);

    private static Dictionary<CharacterId, CharacterInfo> DefaultCharacters() => new()
    {
        [CharacterId.Deirdre] = new(CharacterId.Deirdre, "Жрица Дейрдре",
            "С помощью дарованной ей божественной силы исцеляет и защищает друзей, а на противников направляет праведный гнев. Боги защищают Дейрдре от зла, но не от алкогольного опьянения.", "deirdre"),
        [CharacterId.Fiona] = new(CharacterId.Fiona, "Фиона Вспыльчивая",
            "Хамовитая варварша, отлично владеющая холодным оружием. Крайне вынослива, даже в поглощении крепких напитков.", "fiona"),
        [CharacterId.Gerki] = new(CharacterId.Gerki, "Герки Ловкач",
            "Полурослик-плут: в карманах всегда водится золотишко, отлично прячется в тенях и бьёт исподтишка. Очень удачлив в азартных играх.", "gerki"),
        [CharacterId.Zot] = new(CharacterId.Zot, "Волшебник Зот",
            "Мог бы преподавать теорию магии, если бы не его питомец Пуки - бешеный кролик-алкаш. Огромный арсенал заклятий и отличный карточный фокусник.", "zot"),
    };

    private static CardCatalog FromJson(string json)
    {
        var opt = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
        var raw = JsonSerializer.Deserialize<Raw>(json, opt) ?? throw new InvalidDataException("Пустой каталог.");

        var cards = raw.Cards.Select(c => new CardDefinition(
            c.Id, c.Title, MapKind(c.Kind), c.Text, Enum.Parse<CharacterId>(c.Character),
            Math.Max(1, c.Copies), c.Title.StartsWith("Победная комбинация", StringComparison.OrdinalIgnoreCase))).ToList();

        var drinks = raw.Drinks.Select(d => new DrinkDefinition(
            d.File, d.Title.Trim(), MapDrinkEffect(d.Title), d.Alcohol ?? 0, d.Fortitude,
            d.Chaser, d.Text, Math.Max(1, d.Copies))).ToList();
        return new CardCatalog(cards, drinks);
    }

    public static CardCatalog FromFile(string path) => FromJson(File.ReadAllText(path));

    private static CardKind MapKind(string k) => k switch
    {
        "Действие" => CardKind.Action,
        "Событие" => CardKind.Event,
        "Всегда" or "Условие" => CardKind.Always,
        "АзартнаяИгра" or "Игра" => CardKind.Gamble,
        "Шулерство" or "Обман" => CardKind.Cheat,
        _ => throw new InvalidDataException($"Неизвестный вид карты: {k}")
    };

    private static DrinkEffect MapDrinkEffect(string title) =>
        title.Contains("Пить по кругу", StringComparison.OrdinalIgnoreCase) ? DrinkEffect.BingeRound :
        title.Contains("Кто кого перепьёт", StringComparison.OrdinalIgnoreCase) ? DrinkEffect.BingeContest :
        title.Contains("Выпьем ещё", StringComparison.OrdinalIgnoreCase) ? DrinkEffect.BingeMore :
        DrinkEffect.Normal;

    private sealed class Raw
    {
        public List<RawCard> Cards { get; set; } = new();
        public List<RawDrink> Drinks { get; set; } = new();
    }
    private sealed class RawCard
    {
        public string Id { get; set; } = ""; public string Title { get; set; } = "";
        public string Kind { get; set; } = ""; public string Text { get; set; } = "";
        public string Character { get; set; } = ""; public int Copies { get; set; } = 1;
    }
    private sealed class RawDrink
    {
        public string File { get; set; } = ""; public string Title { get; set; } = "";
        public string Text { get; set; } = ""; public int? Alcohol { get; set; }
        public int Fortitude { get; set; } public bool Chaser { get; set; } public int Copies { get; set; } = 1;
    }
}
