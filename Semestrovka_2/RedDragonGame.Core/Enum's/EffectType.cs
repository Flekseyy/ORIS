namespace RedDragonGame.Core.Enum_s;

public enum EffectType
{
    // играются на своём ходу 
    LoseFortTarget, LoseFortAllOpponents,
    GoldFromAllOpponents, GoldFromTarget, TargetPaysTavern,
    HealSelf, HealTargetForGold, HealAllGoldFromOpponents,
    DrinkTarget, DrinkAll,
    // «Всегда» (ответы)
    IgnoreHarm, CounterAlways, Reflect,
    DrinkIgnore, DrinkAdd, DrinkReduce, DrinkPass, DrinkShare, DrinkToFortitude, DrinkExtra, IgnoreDrinkMod,
    OrderExtra,
    /// <summary>Азартные игры</summary>
    Gambling
}