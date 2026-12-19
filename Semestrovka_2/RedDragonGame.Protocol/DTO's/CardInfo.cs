using RedDragonGame.Protocol.Serializate;

namespace RedDragonGame.Protocol.DTO_s;

/// <summary>
/// Карта персонажа, которую сервер показывает владельцу 
/// </summary>
public sealed class CardInfo
{
    /// <summary>Уникальный номер карты в этой партии (его клиент отправляет серверу).</summary>
    [FieldAndProp(1)]
    public int Id { get; set; }

    [FieldAndProp(2)]
    public string Title { get; set; } = string.Empty;

    /// <summary>Вид: Action, Event, Always, Gamble, Cheat.</summary>
    [FieldAndProp(3)]
    public string Kind { get; set; } = string.Empty;

    /// <summary>Идентификатор карты в каталоге (card_017) — по нему клиент находит картинку.</summary>
    [FieldAndProp(4)]
    public string DefId { get; set; } = string.Empty;

    /// <summary>Текст на карте.</summary>
    [FieldAndProp(5)]
    public string Text { get; set; } = string.Empty;
}
