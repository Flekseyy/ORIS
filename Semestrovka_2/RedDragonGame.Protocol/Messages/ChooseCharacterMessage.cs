using RedDragonGame.Protocol.Serializate;

namespace RedDragonGame.Protocol.Messages;

/// <summary> выбор персонажа в лобби</summary>
public sealed class ChooseCharacterMessage
{
    [FieldAndProp(1)]
    public string CharacterId { get; set; } = string.Empty;
}
