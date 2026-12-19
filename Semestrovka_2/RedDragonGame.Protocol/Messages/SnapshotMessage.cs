using RedDragonGame.Protocol.DTO_s;
using RedDragonGame.Protocol.Serializate;

namespace RedDragonGame.Protocol.Messages;

/// <summary>Общее состояние стола. Приходит всем игрокам после каждого хода</summary>
public sealed class SnapshotMessage
{
    /// <summary>DiscardDraw, Action, OrderDrink, Drink</summary>
    [FieldAndProp(1)] public string Phase { get; set; } = string.Empty;
    [FieldAndProp(2)] public string CurrentPlayerId { get; set; } = string.Empty;
    /// <summary>Кто сейчас должен сделать выбор: ходящий или игрок, которого просят ответить</summary>
    [FieldAndProp(3)] public string ActingPlayerId { get; set; } = string.Empty;
    [FieldAndProp(4)] public List<PlayerInfo> Players { get; set; } = [];
    /// <summary>Карт в общей колоде выпивки.</summary>
    [FieldAndProp(5)] public int DrawPileCount { get; set; }
    /// <summary>Карт в общем сбросе выпивки.</summary>
    [FieldAndProp(6)] public int DiscardPileCount { get; set; }
    [FieldAndProp(7)] public int TavernGold { get; set; }

    /// <summary>Пусто, если окно реакции закрыто. Иначе Card, Reaction, Drink, AfterHarm, AfterDrin.</summary>
    [FieldAndProp(8)] public string PendingKind { get; set; } = string.Empty;
    [FieldAndProp(9)] public string PendingOwnerId { get; set; } = string.Empty;
    [FieldAndProp(10)] public string PendingDefId { get; set; } = string.Empty;
    [FieldAndProp(11)] public string PendingTitle { get; set; } = string.Empty;
    [FieldAndProp(12)] public string PendingTargetId { get; set; } = string.Empty;
    [FieldAndProp(13)] public string PendingDrinkerId { get; set; } = string.Empty;
}
