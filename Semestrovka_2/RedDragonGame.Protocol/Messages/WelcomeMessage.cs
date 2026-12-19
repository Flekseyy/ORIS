using RedDragonGame.Protocol.Serializate;

namespace RedDragonGame.Protocol.Messages;
/// <summary>
/// Подтверждение успешного подключения
/// </summary>
public sealed class WelcomeMessage
{
    [FieldAndProp(1)]
    public string PlayerId { get; set; } = string.Empty;

    [FieldAndProp(2)]
    public string ServerVersion { get; set; } = string.Empty;
}