using RedDragonGame.Protocol.Serializate;

namespace RedDragonGame.Protocol.Messages;

public sealed class ReadyMessage
{
    [FieldAndProp(1)]
    public bool IsReady { get; set; }
}