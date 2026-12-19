using RedDragonGame.Protocol.Serializate;

namespace RedDragonGame.Protocol.DTO_s;

/// <summary>Какую карту и в каком режиме игрок может сыграть в ответ</summary>
public sealed class ReactionOptionInfo
{
    [FieldAndProp(1)] public int CardId { get; set; }
    [FieldAndProp(2)] public int Mode { get; set; }
    [FieldAndProp(3)] public bool NeedsTarget { get; set; }
}
