namespace RedDragonGame.Core.Enum_s;

/// <summary>Вид карты персонажа</summary>
public enum CardKind
{
    /// <summary>«Действие»: играется на этапе действия своего хода</summary>
    Action,
    /// <summary>«Событие»</summary>
    Event,
    /// <summary>«Условие» на картах = «Всегда»: можно сыграть в любой момент, в т.ч. в чужой ход</summary>
    Always,
    /// <summary>«Игра»: азартная игра</summary>
    Gamble,
    /// <summary>«Обман»</summary>
    Cheat
}
