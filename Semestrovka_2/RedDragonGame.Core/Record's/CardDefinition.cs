using RedDragonGame.Core.Enum_s;

namespace RedDragonGame.Core.Record_s;
/// <summary>
/// Описание карты из каталога
/// </summary>
/// <param name="Id">id карты</param>
/// <param name="Title">название карты</param>
/// <param name="Kind">вид</param>
/// <param name="Text">текст</param>
/// <param name="Character">персонаж</param>
/// <param name="Copies">количество копий</param>
/// <param name="IsTrump"></param>
public sealed record CardDefinition(string Id, string Title, CardKind Kind, string Text,
    CharacterId Character, int Copies, bool IsTrump);