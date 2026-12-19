using RedDragonGame.Core.Enum_s;
using RedDragonGame.Core.Record_s;

namespace RedDragonGame.Core.Tavern;

public sealed class TavernPlayer(string id, CharacterInfo character)
{
    public string Id { get; } = id;
    public CharacterInfo Character { get; } = character;
    public int Fortitude { get; internal set; } = character.StartFortitude;
    public int Alcohol { get; internal set; } = character.StartAlcohol;
    public int Gold { get; internal set; } = character.StartGold;
    public bool IsOut { get; internal set; }
    public EliminationReason? OutReason { get; internal set; }
    internal List<CardInstance> HandCards { get; } = new();
    internal List<CardInstance> DeckCards { get; } = new();
    internal List<CardInstance> DiscardCards { get; } = new();
    internal List<DrinkInstance> DrinkStack { get; } = new();
    public IReadOnlyList<CardInstance> Hand => HandCards;
    public int HandCount => HandCards.Count;
    public int DeckCount => DeckCards.Count;
    public int DiscardCount => DiscardCards.Count;
    /// <summary>Сколько напитков лежит в стопке «Выпей меня!».</summary>
    public int DrinkStackCount => DrinkStack.Count;
}
