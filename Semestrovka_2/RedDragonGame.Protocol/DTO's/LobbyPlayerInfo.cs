using RedDragonGame.Protocol.Serializate;

namespace RedDragonGame.Protocol.DTO_s;

/// <summary>Игрок в лобби</summary>
public sealed class LobbyPlayerInfo
{
    [FieldAndProp(1)] public string Id { get; set; } = string.Empty;
    [FieldAndProp(2)] public string Name { get; set; } = string.Empty;
    [FieldAndProp(3)] public bool Ready { get; set; }
    [FieldAndProp(4)] public string CharacterId { get; set; } = string.Empty;
}
