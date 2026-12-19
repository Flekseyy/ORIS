using RedDragonGame.Protocol.DTO_s;
using RedDragonGame.Protocol.Serializate;

namespace RedDragonGame.Protocol.Messages;

/// <summary>Сервер -> клиенты: список персонажей и кто кого занял.</summary>
public sealed class CharactersMessage
{
    [FieldAndProp(1)]
    public List<CharacterDto> Characters { get; set; } = [];
}
