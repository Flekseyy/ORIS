using RedDragonGame.Protocol.Serializate;

namespace RedDragonGame.Protocol.Messages;

/// <summary>Игрок играет карту на своём ходу </summary>
public sealed class PlayCardMessage
{
    [FieldAndProp(1)] public int CardId { get; set; }
    [FieldAndProp(2)] public string TargetId { get; set; } = string.Empty;
    /// <summary>Дополнительные цели </summary>
    [FieldAndProp(3)] public List<string> ExtraTargets { get; set; } = [];
}
