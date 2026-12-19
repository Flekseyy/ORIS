using RedDragonGame.Protocol.DTO_s;
using RedDragonGame.Protocol.Serializate;

namespace RedDragonGame.Protocol.Messages;
/// <summary>
/// Передача карт на руке конкретного игрока
/// </summary>
public sealed class HandMessage
{
    [FieldAndProp(1)]
    public List<CardInfo> Cards { get; set; } = [];
}