using RedDragonGame.Protocol.Serializate;

namespace RedDragonGame.Protocol.Messages;

/// <summary>
/// Игрок отправляет список ID карт, которые хочет сбросить
/// </summary>
public sealed class DiscardMessage
{
    [FieldAndProp(1)]
    public List<int> CardIds { get; set; } = [];
}