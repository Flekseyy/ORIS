using RedDragonGame.Protocol.Serializate;

namespace RedDragonGame.Protocol.Messages;
/// <summary>
/// Сообщение для подключения игрока к серверу
/// </summary>
public sealed class JoinMessage
{
    [FieldAndProp(1)]
    public string Name { get; set; } = string.Empty;

    [FieldAndProp(2)]
    public string Email { get; set; } = string.Empty;
}