using RedDragonGame.Protocol.Serializate;

namespace RedDragonGame.Protocol.DTO_s;

/// <summary>
/// Публичное состояние игрока за столом
/// </summary>
public sealed class PlayerInfo
{
    [FieldAndProp(1)] public string Id { get; set; } = string.Empty;
    [FieldAndProp(2)] public string Name { get; set; } = string.Empty;
    [FieldAndProp(3)] public int Fortitude { get; set; }
    [FieldAndProp(4)] public int Alcohol { get; set; }
    [FieldAndProp(5)] public int Gold { get; set; }
    [FieldAndProp(6)] public int HandCount { get; set; }
    /// <summary>Сколько закрытых карт лежит в стопке «Выпей меня!»</summary>
    [FieldAndProp(7)] public int DrinkCount { get; set; }
    [FieldAndProp(8)] public bool IsOut { get; set; }
    [FieldAndProp(9)] public string CharacterId { get; set; } = string.Empty;
    [FieldAndProp(10)] public string CharacterName { get; set; } = string.Empty;
    [FieldAndProp(11)] public int DeckCount { get; set; }
    [FieldAndProp(12)] public int DiscardCount { get; set; }
}
