namespace RedDragonGame.Core.Enum_s;

/// <summary>Особое поведение напитка</summary>
public enum DrinkEffect
{
    Normal,
    /// <summary>«Пить по кругу!»: тянут ещё один напиток, его выпивают все</summary>
    BingeRound,
    /// <summary>«Кто кого перепьёт?»: все тянут по напитку, победитель забирает по монете</summary>
    BingeContest,
    /// <summary>«Выпьем ещё!»: все берут ещё по напитку</summary>
    BingeMore
}
