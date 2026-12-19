using RedDragonGame.Core.Enum_s;
using RedDragonGame.Core.Event_s;
using RedDragonGame.Core.Record_s;

namespace RedDragonGame.Core.Tavern;

/// <summary>
/// Розыгрыш карт и окно реакции
/// </summary>
public sealed partial class TavernEngine
{
    private enum AfterWindow
    {
        
        None, 
        ToOrderPhase,
        EndTurn,
        StayOrder
    }

    private abstract class Item
    {
        public string OwnerId = "";
        public CardInstance? Card;
        public string? TargetId;
        public bool Cancelled;
        public readonly HashSet<string> Ignored = new();
        public readonly HashSet<string> Passed = new();
        public abstract PendingKind Kind { get; }
        public virtual SourceKinds Source => SourceKinds.None;
        public virtual Stat Affects(TavernEngine e, string playerId) => Stat.None;
        public string Title => Card?.Def.Title ?? "";
    }

    private sealed class PlayItem : Item
    {
        public EffectSpec Spec = null!;
        public List<string> Extra = new();
        public override PendingKind Kind => PendingKind.Card;
        public override SourceKinds Source => Card?.Def.Kind switch
        {
            CardKind.Action => SourceKinds.Action,
            CardKind.Event => SourceKinds.Event,
            CardKind.Always => SourceKinds.Condition,
            _ => SourceKinds.None
        };

        public override Stat Affects(TavernEngine e, string pid)
        {
            var notCaster = pid != OwnerId;
            return Spec.Type switch
            {
                EffectType.LoseFortTarget => pid == TargetId ? Stat.Fortitude : Stat.None,
                EffectType.LoseFortAllOpponents => notCaster ? Stat.Fortitude : Stat.None,
                EffectType.GoldFromAllOpponents => notCaster ? Stat.Gold : Stat.None,
                EffectType.GoldFromTarget or EffectType.TargetPaysTavern => pid == TargetId ? Stat.Gold : Stat.None,
                EffectType.HealTargetForGold => pid == TargetId ? Stat.Fortitude | Stat.Gold : Stat.None,
                EffectType.HealAllGoldFromOpponents => notCaster ? Stat.Fortitude | Stat.Gold : Stat.None,
                EffectType.DrinkTarget => pid == TargetId ? Stat.Alcohol : Stat.None,
                EffectType.DrinkAll => notCaster ? Stat.Alcohol : Stat.None,
                _ => Stat.None
            };
        }
    }

    private sealed class ReactItem : Item
    {
        public EffectSpec Spec = null!;
        public Item Under = null!;
        public override PendingKind Kind => PendingKind.Reaction;
        public override SourceKinds Source => SourceKinds.Condition;

        /// <summary>На кого направлена карта</summary>
        public string? AffectedPlayer => Spec.Type switch
        {
            EffectType.Reflect => (Under as AfterHarmItem)?.AttackerId,
            EffectType.DrinkAdd or EffectType.DrinkReduce => (Under as DrinkItem)?.DrinkerId,
            EffectType.DrinkPass or EffectType.DrinkShare => TargetId,
            _ => null
        };

        public override Stat Affects(TavernEngine e, string pid) =>
            pid != AffectedPlayer ? Stat.None : Spec.Type switch
            {
                EffectType.Reflect => Stat.Fortitude,
                EffectType.DrinkAdd or EffectType.DrinkReduce or EffectType.DrinkPass => Stat.Alcohol,
                EffectType.DrinkShare => Stat.Alcohol | Stat.Fortitude,
                _ => Stat.None
            };
    }

    private sealed class DrinkItem : Item
    {
        public string DrinkerId = "";
        public string DrinkTitle = "";
        public string DrinkDefId = "";
        public int Alcohol, Fortitude;
        public bool IgnoredDrink, ToFortitude;
        public string? ShareWith;
        public override PendingKind Kind => PendingKind.Drink;
    }

    private sealed class AfterHarmItem : Item
    {
        public string VictimId = "", AttackerId = "";
        public int Lost;
        public override PendingKind Kind => PendingKind.AfterHarm;
    }

    private sealed class AfterDrinkItem : Item
    {
        public string DrinkerId = "";
        public override PendingKind Kind => PendingKind.AfterDrink;
    }

    private readonly List<Item> _stack = new();
    private readonly Queue<Item> _followUps = new();
    private readonly Dictionary<string, CardSpec> _specCache = new();
    private AfterWindow _after = AfterWindow.None;
    private string? _waiting;
    /// <summary>Окно реакции открыто: кто-то должен ответить или пасовать</summary>
    public bool HasPending => _stack.Count > 0 && !IsFinished;

    public PendingInfo? Pending
    {
        get
        {
            if (_stack.Count == 0 || _waiting is null) return null;
            var top = _stack[^1];
            var drinker = top is DrinkItem d ? d.DrinkerId : (top as AfterDrinkItem)?.DrinkerId;
            return new PendingInfo(top.Kind, top.OwnerId, top.Card?.Def.Id, top.Card?.Def.Title, top.TargetId, _waiting, drinker);
        }
    }
    /// <summary>Выпивка видна только тому, кто её пьёт</summary>
    public DrinkPreview? GetDrinkPreview(string playerId) =>
        _stack.Count > 0 && _stack[^1] is DrinkItem d && d.DrinkerId == playerId
            ? new DrinkPreview(d.DrinkTitle, d.Alcohol, d.Fortitude) : null;

    /// <summary>Какие карты игрок может сыграть в ответ прямо сейчас</summary>
    public IReadOnlyList<ReactionOption> GetReactionOptions(string playerId)
    {
        if (_stack.Count == 0 || IsFinished) return [];
        return OptionsFor(GetPlayer(playerId), _stack[^1]);
    }

    /// <summary>Сыграть карту с руки на своём ходу</summary>
    public TavernResult PlayCard(string playerId, int cardUid, string? targetId = null, IReadOnlyList<string>? extraTargets = null)
    {
        if (IsFinished) return TavernResult.Fail("Партия уже окончена.");
        if (_stack.Count > 0) return TavernResult.Fail("Сначала нужно завершить окно реакции.");
        if (playerId != CurrentPlayerId) return TavernResult.Fail("Сейчас не ваш ход.");
        var p = GetPlayer(playerId);
        var card = p.HandCards.FirstOrDefault(c => c.Uid == cardUid);
        if (card is null) return TavernResult.Fail("Этой карты нет у вас на руке.");

        var spec = SpecOf(card.Def).Modes[0];
        if (card.Def.Kind is CardKind.Gamble or CardKind.Cheat || !spec.Supported)
            return TavernResult.Fail("Эта карта пока недоступна (азартные игры подключаются позже).");

        if (card.Def.Kind is CardKind.Action or CardKind.Event)
        {
            if (Phase != TurnPhase.Action) return TavernResult.Fail("Эта карта играется на этапе действия.");
        }
        else if (spec.Type == EffectType.OrderExtra)
        {
            if (Phase != TurnPhase.OrderDrink) return TavernResult.Fail("Эта карта играется на этапе заказа выпивки.");
        }
        else return TavernResult.Fail("Эту карту можно сыграть только в ответ на другую.");

        if (spec.NeedsTarget)
        {
            var err = ValidateOpponent(playerId, targetId);
            if (err is not null) return TavernResult.Fail(err);
        }
        var extra = extraTargets?.ToList() ?? new List<string>();
        if (spec.Type == EffectType.OrderExtra)
        {
            if (extra.Count != spec.Amount) return TavernResult.Fail($"Нужно указать {spec.Amount} получателей выпивки.");
            foreach (var id in extra)
            {
                var err = ValidateOpponent(playerId, id);
                if (err is not null) return TavernResult.Fail(err);
            }
        }
        if (spec.Cost > 0 && p.Gold <= spec.Cost) return TavernResult.Fail("Не хватает золота.");

        var events = new List<TavernEvent>();
        p.HandCards.Remove(card); p.DiscardCards.Add(card);
        PayTavern(p, spec.Cost, events);

        var item = new PlayItem { OwnerId = playerId, Card = card, Spec = spec, TargetId = spec.NeedsTarget ? targetId : null, Extra = extra };
        _after = spec.Type == EffectType.OrderExtra ? AfterWindow.StayOrder : AfterWindow.ToOrderPhase;
        events.Add(new CardPlayed(playerId, card.Uid, card.Def.Id, card.Def.Title, item.TargetId));
        Push(item);
        Advance(events);
        return TavernResult.Ok(events);
    }

    /// <summary>Сыграть карту «Всегда» в ответ на текущую карту/выпивку</summary>
    public TavernResult PlayReaction(string playerId, int cardUid, int mode = 0, string? targetId = null)
    {
        if (IsFinished) return TavernResult.Fail("Партия уже окончена.");
        if (_stack.Count == 0) return TavernResult.Fail("Сейчас не на что отвечать.");
        if (_waiting != playerId) return TavernResult.Fail("Сейчас не ваша очередь отвечать.");

        var p = GetPlayer(playerId);
        var card = p.HandCards.FirstOrDefault(c => c.Uid == cardUid);
        if (card is null) return TavernResult.Fail("Этой карты нет у вас на руке.");
        var spec = SpecOf(card.Def);
        if (mode < 0 || mode >= spec.Modes.Count) return TavernResult.Fail("Неверный режим карты.");
        var eff = spec.Modes[mode];

        var top = _stack[^1];
        if (!Eligible(p, eff, top)) return TavernResult.Fail("Эту карту сейчас нельзя сыграть.");
        if (eff.NeedsTarget)
        {
            var err = ValidateOpponent(playerId, targetId);
            if (err is not null) return TavernResult.Fail(err);
        }

        var events = new List<TavernEvent>();
        p.HandCards.Remove(card); p.DiscardCards.Add(card);
        PayTavern(p, eff.Cost, events);

        top.Passed.Clear();
        var item = new ReactItem { OwnerId = playerId, Card = card, Spec = eff, Under = top, TargetId = eff.NeedsTarget ? targetId : null };
        events.Add(new ReactionPlayed(playerId, card.Uid, card.Def.Id, card.Def.Title, item.TargetId));
        Push(item);
        Advance(events);
        return TavernResult.Ok(events);
    }

    /// <summary>Отказаться отвечат.</summary>
    public TavernResult PassReaction(string playerId)
    {
        if (IsFinished) return TavernResult.Fail("Партия уже окончена.");
        if (_stack.Count == 0) return TavernResult.Fail("Сейчас не на что отвечать.");
        if (_waiting != playerId) return TavernResult.Fail("Сейчас не ваша очередь отвечать.");
        var events = new List<TavernEvent> { new ReactionPassed(playerId) };
        _stack[^1].Passed.Add(playerId);
        Advance(events);
        return TavernResult.Ok(events);
    }
    

    private CardSpec SpecOf(CardDefinition def)
    {
        if (!_specCache.TryGetValue(def.Id, out var spec)) _specCache[def.Id] = spec = CardRules.For(def);
        return spec;
    }

    private string? ValidateOpponent(string playerId, string? targetId)
    {
        var t = _players.FirstOrDefault(x => x.Id == targetId);
        if (t is null || t.IsOut) return "Нужно выбрать игрока, который ещё в игре.";
        if (t.Id == playerId) return "Нужно выбрать соперника, а не себя.";
        return null;
    }

    private void PayTavern(TavernPlayer p, int amount, List<TavernEvent> events)
    {
        if (amount <= 0) return;
        ApplyStats(p, 0, 0, -amount, events);
        TavernGold += amount;
    }

    private void Push(Item item)
    {
        _stack.Add(item);
        _waiting = null;
    }

    private bool Eligible(TavernPlayer p, EffectSpec eff, Item top)
    {
        if (!eff.Supported || p.IsOut) return false;
        if (eff.Cost > 0 && p.Gold <= eff.Cost) return false;
        var pid = p.Id;
        switch (eff.Type)
        {
            case EffectType.IgnoreHarm:
                return top is PlayItem or ReactItem && !top.Cancelled && top.OwnerId != pid && !top.Ignored.Contains(pid)
                       && (top.Affects(this, pid) & eff.Stats) != 0 && (eff.Sources & top.Source) != 0;
            case EffectType.CounterAlways:
                return top is ReactItem r && !r.Cancelled && r.OwnerId != pid;
            case EffectType.Reflect:
                return top is AfterHarmItem h && h.VictimId == pid && !GetPlayer(h.AttackerId).IsOut;
            case EffectType.DrinkIgnore:
                return top is DrinkItem d1 && d1.DrinkerId == pid && !d1.IgnoredDrink;
            case EffectType.DrinkAdd:
                return top is DrinkItem d2 && d2.DrinkerId != pid && !GetPlayer(d2.DrinkerId).IsOut;
            case EffectType.DrinkReduce:
                return top is DrinkItem d3 && d3.DrinkerId == pid && d3.Alcohol > 0;
            case EffectType.DrinkPass:
            case EffectType.DrinkShare:
                return top is DrinkItem d4 && d4.DrinkerId == pid && d4.ShareWith is null && _players.Any(x => !x.IsOut && x.Id != pid);
            case EffectType.DrinkToFortitude:
                return top is DrinkItem d5 && d5.DrinkerId == pid && !d5.ToFortitude;
            case EffectType.DrinkExtra:
                return top is AfterDrinkItem a && a.DrinkerId != pid && !GetPlayer(a.DrinkerId).IsOut;
            case EffectType.IgnoreDrinkMod:
                return top is ReactItem m && !m.Cancelled && m.OwnerId != pid && m.Under is DrinkItem md && md.DrinkerId == pid
                       && m.Spec.Type is EffectType.DrinkAdd or EffectType.DrinkReduce or EffectType.DrinkPass
                           or EffectType.DrinkShare or EffectType.DrinkToFortitude;
            default:
                return false;
        }
    }

    private List<ReactionOption> OptionsFor(TavernPlayer p, Item top)
    {
        var list = new List<ReactionOption>();
        foreach (var c in p.HandCards)
        {
            if (c.Def.Kind != CardKind.Always) continue;
            var spec = SpecOf(c.Def);
            for (var i = 0; i < spec.Modes.Count; i++)
                if (Eligible(p, spec.Modes[i], top)) list.Add(new ReactionOption(c.Uid, i, spec.Modes[i].NeedsTarget));
        }
        return list;
    }

    private TavernPlayer? NextResponder(Item top)
    {
        var start = _players.FindIndex(x => x.Id == top.OwnerId);
        if (start < 0) start = 0;
        for (var i = 0; i < _players.Count; i++)
        {
            var p = _players[(start + i) % _players.Count];
            if (p.IsOut || top.Passed.Contains(p.Id)) continue;
            if (OptionsFor(p, top).Count > 0) return p;
        }
        return null;
    }

    /// <summary>Крутит окно реакции: ждёт ответа, либо разрешает верхнюю карту и идёт дальше</summary>
    private void Advance(List<TavernEvent> events)
    {
        while (true)
        {
            if (IsFinished) { _stack.Clear(); _followUps.Clear(); _waiting = null; return; }

            if (_stack.Count == 0)
            {
                if (_followUps.Count > 0) { Push(_followUps.Dequeue()); continue; }
                _waiting = null;
                CompleteOriginal(events);
                return;
            }

            var top = _stack[^1];
            var next = NextResponder(top);
            if (next is not null)
            {
                _waiting = next.Id;
                events.Add(new ReactionRequested(next.Id, top.Kind));
                return;
            }

            _stack.RemoveAt(_stack.Count - 1);
            ResolveItem(top, events);
            ResolveEliminations(events);
        }
    }

    private void CompleteOriginal(List<TavernEvent> events)
    {
        var after = _after;
        _after = AfterWindow.None;
        if (IsFinished) return;
        if (after == AfterWindow.ToOrderPhase) Phase = TurnPhase.OrderDrink;
        if (after == AfterWindow.EndTurn) { EndTurn(events); return; }
        FinishTurnIfNeeded(events);
    }

    private void ResolveItem(Item item, List<TavernEvent> events)
    {
        switch (item)
        {
            case PlayItem pi: ResolvePlay(pi, events); break;
            case ReactItem ri: ResolveReaction(ri, events); break;
            case DrinkItem di: ResolveDrinkItem(di, events); break;
        }
    }

    private void ResolvePlay(PlayItem pi, List<TavernEvent> events)
    {
        if (pi.Cancelled) { events.Add(new EffectCancelled(pi.Title)); return; }
        var caster = GetPlayer(pi.OwnerId);
        var spec = pi.Spec;
        var n = spec.Amount;
        var lost = new Dictionary<string, int>();
        var opponents = _players.Where(x => !x.IsOut && x.Id != caster.Id).ToList();

        bool Skip(TavernPlayer p)
        {
            if (!pi.Ignored.Contains(p.Id)) return false;
            events.Add(new EffectIgnored(p.Id, pi.Title));
            return true;
        }
        void Lose(TavernPlayer p, int amount)
        {
            var actual = Math.Min(amount, p.Fortitude);
            if (actual <= 0) return;
            ApplyStats(p, -actual, 0, 0, events);
            lost[p.Id] = lost.GetValueOrDefault(p.Id) + actual;
        }
        void Transfer(TavernPlayer from, TavernPlayer to, int amount)
        {
            var actual = Math.Min(amount, from.Gold);
            if (actual <= 0) return;
            ApplyStats(from, 0, 0, -actual, events);
            ApplyStats(to, 0, 0, actual, events);
        }
        void EnqueueDrink(TavernPlayer p)
        {
            var d = DrawNonBinge(events);
            if (d is null) return;
            _followUps.Enqueue(MakeDrinkItem(p, d, () => DrawNonBinge(events)));
        }

        var target = pi.TargetId is null ? null : GetPlayer(pi.TargetId);
        switch (spec.Type)
        {
            case EffectType.LoseFortTarget:
                if (target is { IsOut: false } && !Skip(target)) Lose(target, n);
                break;
            case EffectType.LoseFortAllOpponents:
                foreach (var o in opponents) if (!Skip(o)) Lose(o, n);
                break;
            case EffectType.GoldFromAllOpponents:
                foreach (var o in opponents) if (!Skip(o)) Transfer(o, caster, n);
                break;
            case EffectType.GoldFromTarget:
                if (target is { IsOut: false } && !Skip(target)) Transfer(target, caster, n);
                break;
            case EffectType.TargetPaysTavern:
                if (target is { IsOut: false } && !Skip(target))
                {
                    var actual = Math.Min(n, target.Gold);
                    ApplyStats(target, 0, 0, -actual, events);
                    TavernGold += actual;
                }
                break;
            case EffectType.HealSelf:
                ApplyStats(caster, n, 0, 0, events);
                break;
            case EffectType.HealTargetForGold:
                if (target is { IsOut: false } && !Skip(target))
                {
                    ApplyStats(target, n, 0, 0, events);
                    Transfer(target, caster, 1);
                }
                break;
            case EffectType.HealAllGoldFromOpponents:
                ApplyStats(caster, n, 0, 0, events);
                foreach (var o in opponents)
                    if (!Skip(o)) { ApplyStats(o, n, 0, 0, events); Transfer(o, caster, 1); }
                break;
            case EffectType.DrinkTarget:
                if (target is { IsOut: false } && !Skip(target)) EnqueueDrink(target);
                break;
            case EffectType.DrinkAll:
                EnqueueDrink(caster);
                foreach (var o in opponents) if (!Skip(o)) EnqueueDrink(o);
                break;
            case EffectType.OrderExtra:
                foreach (var id in pi.Extra)
                {
                    var t = GetPlayer(id);
                    if (t.IsOut) continue;
                    var d = DrawDrinkDeck(events);
                    if (d is null) continue;
                    t.DrinkStack.Add(d);
                    events.Add(new DrinkOrdered(caster.Id, id));
                }
                break;
        }
        
        foreach (var (victim, amount) in lost)
            _followUps.Enqueue(new AfterHarmItem { OwnerId = victim, VictimId = victim, AttackerId = caster.Id, Lost = amount });
    }

    private void ResolveReaction(ReactItem ri, List<TavernEvent> events)
    {
        if (ri.Cancelled) { events.Add(new EffectCancelled(ri.Title)); return; }
        var affected = ri.AffectedPlayer;
        if (affected is not null && ri.Ignored.Contains(affected))
        {
            events.Add(new EffectIgnored(affected, ri.Title));
            return;
        }
        var under = ri.Under;
        var n = ri.Spec.Amount;
        switch (ri.Spec.Type)
        {
            case EffectType.IgnoreHarm:
                under.Ignored.Add(ri.OwnerId);
                events.Add(new EffectIgnored(ri.OwnerId, under.Title));
                break;
            case EffectType.CounterAlways:
            case EffectType.IgnoreDrinkMod:
                under.Cancelled = true;
                break;
            case EffectType.Reflect:
            {
                var h = (AfterHarmItem)under;
                var attacker = GetPlayer(h.AttackerId);
                if (!attacker.IsOut) ApplyStats(attacker, -Math.Min(n, attacker.Fortitude), 0, 0, events);
                break;
            }
            case EffectType.DrinkIgnore:
                ((DrinkItem)under).IgnoredDrink = true;
                break;
            case EffectType.DrinkAdd:
                ((DrinkItem)under).Alcohol += n;
                break;
            case EffectType.DrinkReduce:
            {
                var d = (DrinkItem)under;
                d.Alcohol = Math.Max(0, d.Alcohol - n);
                break;
            }
            case EffectType.DrinkPass:
            {
                var d = (DrinkItem)under;
                events.Add(new DrinkPassed(d.DrinkerId, ri.TargetId!));
                d.DrinkerId = ri.TargetId!;
                d.OwnerId = ri.TargetId!;
                break;
            }
            case EffectType.DrinkShare:
                ((DrinkItem)under).ShareWith = ri.TargetId;
                break;
            case EffectType.DrinkToFortitude:
                ((DrinkItem)under).ToFortitude = true;
                break;
            case EffectType.DrinkExtra:
            {
                var drinker = GetPlayer(((AfterDrinkItem)under).DrinkerId);
                var d = DrawNonBinge(events);
                if (d is not null && !drinker.IsOut)
                    _followUps.Enqueue(MakeDrinkItem(drinker, d, () => DrawNonBinge(events)));
                break;
            }
        }
    }

    private DrinkItem MakeDrinkItem(TavernPlayer drinker, DrinkInstance first, Func<DrinkInstance?> next)
    {
        var (a, f) = DrinkChain(first, next);
        return new DrinkItem
        {
            OwnerId = drinker.Id, DrinkerId = drinker.Id,
            DrinkTitle = first.Def.Title, DrinkDefId = first.Def.Id,
            Alcohol = a, Fortitude = f
        };
    }

    private void ResolveDrinkItem(DrinkItem di, List<TavernEvent> events)
    {
        var drinker = GetPlayer(di.DrinkerId);
        if (di.Cancelled || di.IgnoredDrink)
        {
            events.Add(new EffectIgnored(drinker.Id, di.DrinkTitle));
            return;
        }
        events.Add(new DrinkRevealed(drinker.Id, di.DrinkDefId, di.DrinkTitle, di.Alcohol, di.Fortitude));

        if (di.ShareWith is not null && !GetPlayer(di.ShareWith).IsOut)
        {
            var other = GetPlayer(di.ShareWith);
            var ha = Half(di.Alcohol); var hf = Half(di.Fortitude);
            ApplyDrink(drinker, hf, ha, di.ToFortitude, events);
            ApplyDrink(other, hf, ha, false, events);
        }
        else ApplyDrink(drinker, di.Fortitude, di.Alcohol, di.ToFortitude, events);

        if (!drinker.IsOut) _followUps.Enqueue(new AfterDrinkItem { OwnerId = drinker.Id, DrinkerId = drinker.Id });
    }

    private void ApplyDrink(TavernPlayer p, int fort, int alc, bool alcoholToFortitude, List<TavernEvent> events)
    {
        if (alcoholToFortitude) ApplyStats(p, fort + alc, 0, 0, events);
        else ApplyStats(p, fort, alc, 0, events);
    }
    private static int Half(int x) => x >= 0 ? (x + 1) / 2 : -((-x + 1) / 2);
}
