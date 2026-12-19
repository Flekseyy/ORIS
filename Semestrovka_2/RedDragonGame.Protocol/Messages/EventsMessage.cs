using RedDragonGame.Protocol.DTO_s;
using RedDragonGame.Protocol.Serializate;

namespace RedDragonGame.Protocol.Messages;
/// <summary>
/// Передача списка игровых событий
/// </summary>

public sealed class EventsMessage
{
    [FieldAndProp(1)]
    public List<EventInfo> Items { get; set; } = [];
}