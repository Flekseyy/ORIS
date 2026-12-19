using RedDragonGame.Protocol.DTO_s;
using RedDragonGame.Protocol.Serializate;

namespace RedDragonGame.Protocol.Messages;
/// <summary>
/// Информация обо всех игроках в лобби
/// </summary>
public sealed class LobbyMessage
{
    [FieldAndProp(1)]
    public List<LobbyPlayerInfo> Players { get; set; } = [];
}