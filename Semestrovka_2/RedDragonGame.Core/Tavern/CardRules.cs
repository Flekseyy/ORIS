using System.Text.RegularExpressions;
using RedDragonGame.Core.Enum_s;
using RedDragonGame.Core.Record_s;

namespace RedDragonGame.Core.Tavern;
//todo пересмотреть 
/// <summary>Правила карт: по тексту на карте определяется, что она делает.</summary>
public static class CardRules
{
    public static CardSpec For(CardDefinition def)
    {
        var t = def.Text.Replace('\n', ' ');
        var modes = new List<EffectSpec>();

        if (def.Kind is CardKind.Gamble or CardKind.Cheat)
            return new CardSpec([new EffectSpec(EffectType.Gambling)]);

        if (def.Kind is CardKind.Action or CardKind.Event)
        {
            modes.Add(ParseAction(t));
            return new CardSpec(modes);
        }

        //Всегда
        var parts = Regex.Split(t, @"\s+ИЛИ\s+");
        foreach (var part in parts) modes.Add(ParseReaction(part));
        
        var pay = Regex.Match(t, @"заплатите (\d+) золотой");
        if (pay.Success)
            for (var i = 0; i < modes.Count; i++) modes[i] = modes[i] with { Cost = int.Parse(pay.Groups[1].Value) };
        return new CardSpec(modes);
    }

    private static EffectSpec ParseAction(string t)
    {
        var n = FirstNumber(t);
        if (t.Contains("теряет") && t.Contains("Здоров"))
            return t.Contains("Каждый соперник")
                ? new(EffectType.LoseFortAllOpponents, n)
                : new(EffectType.LoseFortTarget, n, NeedsTarget: true);
        if (t.Contains("Восстанавливает вам и вашим соперникам"))
            return new(EffectType.HealAllGoldFromOpponents, n);
        if (t.Contains("Восстанавливает") && t.Contains("выбранному"))
            return new(EffectType.HealTargetForGold, n, NeedsTarget: true);
        if (t.Contains("Восстанавливает") || t.Contains("Восстанавливаете"))
            return new(EffectType.HealSelf, n);
        if (t.Contains("в счёт заведения"))
            return new(EffectType.TargetPaysTavern, n, NeedsTarget: true);
        if (t.Contains("Каждый игрок даёт вам") || t.Contains("Каждый соперник даёт вам"))
            return new(EffectType.GoldFromAllOpponents, n);
        if (t.Contains("даёт вам") || t.Contains("отдаёт вам") || t.Contains("Заберите у выбранного"))
            return new(EffectType.GoldFromTarget, n, NeedsTarget: true);
        if (t.Contains("Выбранный вами соперник должен вытянуть"))
            return new(EffectType.DrinkTarget, NeedsTarget: true);
        if (t.Contains("берут ещё по одной карте Напитка"))
            return new(EffectType.DrinkAll);
        return new(EffectType.Gambling);
    }

    private static EffectSpec ParseReaction(string t)
    {
        var low = t.ToLowerInvariant();

        if (t.Contains("Я так не думаю") || low.Contains("игнорирует карту условия. ")
            && low.Contains("отменить только другой"))
            return new(EffectType.CounterAlways);
        if (low.Contains("игнорирует карту условия.") && low.Contains("может быть отменена"))
            return new(EffectType.CounterAlways);
        if (low.Contains("игнорирует карту условия.") && low.Contains("можно отменить"))
            return new(EffectType.CounterAlways);
        if (low.Contains("заставил вас потерять здоровье"))
            return new(EffectType.Reflect, FirstNumber(t));
        if (low.Contains("ту карту условия, которая была направлена на изменение вашего напитка"))
            return new(EffectType.IgnoreDrinkMod);
        if (low.Contains("игнорир") && low.Contains("карту напитка"))
            return new(EffectType.DrinkIgnore);
        if (low.Contains("игнорир") && (low.Contains("карту действия") || low.Contains("карты действия") ||
                                        low.Contains("карту условия")))
        {
            var stats = Stat.None;
            if (low.Contains("здоров")) stats |= Stat.Fortitude;
            if (low.Contains("опьян")) stats |= Stat.Alcohol;
            if (low.Contains("богатств")) stats |= Stat.Gold;
            var src = SourceKinds.None;
            if (low.Contains("действия") || low.Contains("действие")) src |= SourceKinds.Action;
            if (low.Contains("условия") || low.Contains("условие")) src |= SourceKinds.Condition;
            if (low.Contains("события")) src |= SourceKinds.Event;
            return new(EffectType.IgnoreHarm, Stats: stats, Sources: src);
        }

        if (low.Contains("должны заплатить") && low.Contains("сделать ставку") && !low.Contains("покин"))
            return new(EffectType.IgnoreHarm, Stats: Stat.Gold, Sources: SourceKinds.All);
        if (low.Contains("увеличивает содержание алкоголя"))
            return new(EffectType.DrinkAdd, FirstNumber(t));
        if (low.Contains("уменьшает содержание алкоголя"))
            return new(EffectType.DrinkReduce, low.Contains("две единиц") ? 2 : FirstNumber(t));
        if (low.Contains("отдайте") && low.Contains("напиток"))
            return new(EffectType.DrinkPass, NeedsTarget: true);
        if (low.Contains("разделит с вами ваш напиток"))
            return new(EffectType.DrinkShare, NeedsTarget: true);
        if (low.Contains("прибавляет алкогольность"))
            return new(EffectType.DrinkToFortitude);
        if ((low.Contains("после того") && low.Contains("соперник выпил")))
            return new(EffectType.DrinkExtra);
        if (low.Contains("во время фазы покупки напитков"))
            return new(EffectType.OrderExtra, 2, Cost: 1);
        return new(EffectType.Gambling);
    }

    private static int FirstNumber(string t)
    {
        var m = Regex.Match(t, @"\b(\d+)\b");
        return m.Success ? int.Parse(m.Groups[1].Value) : 0;
    }
}
