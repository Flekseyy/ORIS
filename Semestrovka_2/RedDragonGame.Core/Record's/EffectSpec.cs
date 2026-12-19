using RedDragonGame.Core.Enum_s;

namespace RedDragonGame.Core.Record_s;

/// <param name="Amount">Основное число эффекта (урон, лечение, крепость, монеты).</param>
/// <param name="Cost">Сколько золота нужно заплатить таверне при розыгрыше карты.</param>
public sealed record EffectSpec(EffectType Type, int Amount = 0, int Cost = 0,
    Stat Stats = Stat.None, SourceKinds Sources = SourceKinds.None, bool NeedsTarget = false)
{
    public bool Supported => Type != EffectType.Gambling;
}