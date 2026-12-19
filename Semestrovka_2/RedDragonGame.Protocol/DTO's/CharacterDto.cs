using RedDragonGame.Protocol.Serializate;

namespace RedDragonGame.Protocol.DTO_s;

/// <summary>Персонаж для экрана выбора. Имя, описание и ключ портрета приходят с сервера</summary>
public sealed class CharacterDto
{
    [FieldAndProp(1)] public string Id { get; set; } = string.Empty;
    [FieldAndProp(2)] public string Name { get; set; } = string.Empty;
    [FieldAndProp(3)] public string Description { get; set; } = string.Empty;
    /// <summary>Ключ картинки на клиенте</summary>
    [FieldAndProp(4)] public string PortraitKey { get; set; } = string.Empty;
    /// <summary>Id игрока, занявшего персонажа</summary>
    [FieldAndProp(5)] public string TakenBy { get; set; } = string.Empty;
}
