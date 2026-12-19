using RedDragonGame.Protocol.Serializate;

namespace RedDragonGame.Protocol.Messages;


public sealed class KeyExchangeMessage
{
    [FieldAndProp(1)]
    public string  PublicKey { get; set; } = string.Empty;
}