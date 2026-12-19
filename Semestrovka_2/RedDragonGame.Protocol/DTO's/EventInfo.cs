using RedDragonGame.Protocol.Serializate;

namespace RedDragonGame.Protocol.DTO_s;

/// <summary>
/// Игровое событие для журнала и анимаций
/// </summary>
public sealed class EventInfo
{
    [FieldAndProp(1)] public string Kind { get; set; } = string.Empty;
    [FieldAndProp(2)] public string ActorId { get; set; } = string.Empty;
    [FieldAndProp(3)] public string TargetId { get; set; } = string.Empty;
    [FieldAndProp(4)] public int CardId { get; set; }
    [FieldAndProp(5)] public string DrinkTitle { get; set; } = string.Empty;
    [FieldAndProp(6)] public int FortitudeDelta { get; set; }
    [FieldAndProp(7)] public int AlcoholDelta { get; set; }
    [FieldAndProp(8)] public int GoldDelta { get; set; }
    [FieldAndProp(9)] public string Reason { get; set; } = string.Empty;
    [FieldAndProp(10)] public int Count { get; set; }
    [FieldAndProp(11)] public string WinnerId { get; set; } = string.Empty;
    [FieldAndProp(12)] public string DefId { get; set; } = string.Empty;
    [FieldAndProp(13)] public string Title { get; set; } = string.Empty;
}
