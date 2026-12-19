using RedDragonGame.Core.Enum_s;
using RedDragonGame.Core.Tavern;
using RedDragonGame.Protocol;

namespace RedDragonGame.Server;

/// <summary>
/// Состояние одного подключённого клиента в рамках игровой сессии
/// </summary>
public sealed class ClientSession(string id, PacketConnection connection)
{
    public string Id { get; } = id;
    public string Name { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public PacketConnection Connection { get; } = connection;
    /// <summary>Выбранный персонаж </summary>
    public CharacterId? Character { get; set; }
    public bool IsReady { get; set; }
    public bool IsInGame { get; set; }
}
