using RedDragonGame.Core.Enum_s;
using RedDragonGame.Core.Event_s;
using RedDragonGame.Core.Record_s;

namespace RedDragonGame.Core.Tavern;

/// <summary>
/// Правила «Таверны Красный Дракон»
/// </summary>
public sealed partial class TavernEngine
{
    private const int HandSize = 7;
    private const int MaxStat = 20;

    private readonly Random _rng;
    private readonly List<TavernPlayer> _players = new();
    private readonly List<DrinkInstance> _drinkDeck = new();
    private readonly List<DrinkInstance> _drinkDiscard = new();
    private readonly int _uid;
    private int _currentIndex;

    public TavernEngine(IReadOnlyList<(string Id, CharacterId Character)> players, CardCatalog catalog, Random? rng = null)
    {
        _rng = rng ?? Random.Shared;
        if (players.Count is < 2 or > 4) throw new ArgumentException("В партии должно быть от 2 до 4 игроков.");
        if (players.Select(p => p.Character).Distinct().Count() != players.Count)
            throw new ArgumentException("Персонажи не должны повторяться.");
        if (players.Select(p => p.Id).Distinct().Count() != players.Count)
            throw new ArgumentException("Идентификаторы игроков должны быть уникальны.");

        foreach (var (id, character) in players)
        {
            var player = new TavernPlayer(id, catalog.Characters[character]);
            foreach (var def in catalog.Cards.Where(c => c.Character == character))
                for (var i = 0; i < def.Copies; i++) player.DeckCards.Add(new CardInstance(++_uid, def));
            Shuffle(player.DeckCards);
            for (var i = 0; i < HandSize; i++) DrawCard(player, null);
            _players.Add(player);
        }

        foreach (var def in catalog.Drinks)
            for (var i = 0; i < def.Copies; i++) _drinkDeck.Add(new DrinkInstance(++_uid, def));
        Shuffle(_drinkDeck);
        foreach (var p in _players) p.DrinkStack.Add(PopDrinkDeck()!);

        _currentIndex = _rng.Next(_players.Count);
        Phase = TurnPhase.DiscardDraw;
    }

    public IReadOnlyList<TavernPlayer> Players => _players;
    public TurnPhase Phase { get; private set; }
    public string CurrentPlayerId => _players[_currentIndex].Id;
    public int DrinkDeckCount => _drinkDeck.Count;
    public int DrinkDiscardCount => _drinkDiscard.Count;
    public int TavernGold { get; private set; }
    public bool IsFinished => Phase == TurnPhase.Finished;
    public IReadOnlyList<string> WinnerIds { get; private set; } = [];

    public TavernPlayer GetPlayer(string id) => _players.First(p => p.Id == id);
    
    public IReadOnlyList<TavernEvent> StartEvents() => [new TurnStarted(CurrentPlayerId)];

    /// <summary>Этап 1: сбросить любые карты (можно ни одной) и добрать до 7</summary>
    public TavernResult DiscardAndDraw(string playerId, IReadOnlyList<int> cardUids)
    {
        var check = CheckTurn(playerId, TurnPhase.DiscardDraw);
        if (check is not null) return TavernResult.Fail(check);
        var p = GetPlayer(playerId);

        if (cardUids.Distinct().Count() != cardUids.Count) return TavernResult.Fail("Карты в списке повторяются.");
        var toDiscard = new List<CardInstance>();
        foreach (var uid in cardUids)
        {
            var card = p.HandCards.FirstOrDefault(c => c.Uid == uid);
            if (card is null) return TavernResult.Fail("Этой карты нет у вас на руке.");
            toDiscard.Add(card);
        }

        var events = new List<TavernEvent>();
        foreach (var c in toDiscard) { p.HandCards.Remove(c); p.DiscardCards.Add(c); }
        if (toDiscard.Count > 0) events.Add(new CardsDiscarded(playerId, toDiscard.Count));

        var drawn = 0;
        while (p.HandCards.Count < HandSize && DrawCard(p, events)) drawn++;
        if (drawn > 0) events.Add(new CardsDrawn(playerId, drawn));

        Phase = TurnPhase.Action;
        return TavernResult.Ok(events);
    }

    /// <summary>Этап 2: пропустить действие</summary>
    public TavernResult SkipAction(string playerId)
    {
        var check = CheckTurn(playerId, TurnPhase.Action);
        if (check is not null) return TavernResult.Fail(check);
        Phase = TurnPhase.OrderDrink;
        return TavernResult.Ok([]);
    }

    /// <summary>Этап 3: взять верхнюю карту колоды выпивки и вслепую положить в «Выпей меня!» другого игрока. Бесплатно.</summary>
    public TavernResult OrderDrink(string playerId, string targetId)
    {
        var check = CheckTurn(playerId, TurnPhase.OrderDrink);
        if (check is not null) return TavernResult.Fail(check);
        var target = _players.FirstOrDefault(p => p.Id == targetId);
        if (target is null || target.IsOut) return TavernResult.Fail("Нужно выбрать игрока, который ещё в игре.");
        if (targetId == playerId) return TavernResult.Fail("Выпивку нужно заказать другому игроку.");

        var events = new List<TavernEvent>();
        var drink = DrawDrinkDeck(events);
        if (drink is not null)
        {
            target.DrinkStack.Add(drink);
            events.Add(new DrinkOrdered(playerId, targetId));
        }
        Phase = TurnPhase.Drink;

        ResolveEliminations(events);
        FinishTurnIfNeeded(events);
        return TavernResult.Ok(events);
    }

    /// <summary>Этап 4 (кутёж): открыть верхнюю карту своей стопки «Выпей меня!» и применить её</summary>
    public TavernResult Drink(string playerId)
    {
        var check = CheckTurn(playerId, TurnPhase.Drink);
        if (check is not null) return TavernResult.Fail(check);
        var p = GetPlayer(playerId);
        var events = new List<TavernEvent>();

        if (p.DrinkStack.Count == 0)
        {
            events.Add(new Sobered(playerId, 1));
            ApplyStats(p, 0, -1, 0, events);
        }
        else
        {
            var first = PopLast(p.DrinkStack);
            if (!first.Def.IsBinge)
            {
                var item = MakeDrinkItem(p, first, () => p.DrinkStack.Count == 0 ? null : PopLast(p.DrinkStack));
                _after = AfterWindow.EndTurn;
                Push(item);
                Advance(events);
                return TavernResult.Ok(events);
            }
            ResolveFirstDrink(p, first, events);
        }

        ResolveEliminations(events);
        if (!IsFinished) EndTurn(events);
        return TavernResult.Ok(events);
    }

    /// <summary>Игрок вышел из партии (отключился): золото делится как при отключке</summary>
    public TavernResult RemovePlayer(string playerId)
    {
        var p = _players.FirstOrDefault(x => x.Id == playerId);
        if (p is null || p.IsOut || IsFinished) return TavernResult.Fail("Игрок уже не в игре.");
        var events = new List<TavernEvent>();
        var wasCurrent = CurrentPlayerId == playerId;
        Eliminate(new List<TavernPlayer> { p }, EliminationReason.PassedOut, events);
        CheckGameEnd(events, new List<TavernPlayer> { p });
        if (_stack.Count > 0) { Advance(events); return TavernResult.Ok(events); }
        if (!IsFinished && wasCurrent) EndTurn(events);
        return TavernResult.Ok(events);
    }

    private void ResolveFirstDrink(TavernPlayer p, DrinkInstance first, List<TavernEvent> events)
    {
        if (!first.Def.IsBinge)
        {
            var (a, f) = DrinkChain(first, () => p.DrinkStack.Count == 0 ? null : PopLast(p.DrinkStack));
            events.Add(new DrinkRevealed(p.Id, first.Def.Id, first.Def.Title, a, f));
            ApplyStats(p, f, a, 0, events);
            return;
        }

        _drinkDiscard.Add(first);
        events.Add(new DrinkRevealed(p.Id, first.Def.Id, first.Def.Title, 0, 0));
        var alive = _players.Where(x => !x.IsOut).ToList();

        switch (first.Def.Effect)
        {
            case DrinkEffect.BingeRound:
            {
                var d = DrawNonBinge(events);
                if (d is null) break;
                var (a, f) = DrinkChain(d, () => DrawNonBinge(events));
                foreach (var pl in alive)
                {
                    events.Add(new DrinkRevealed(pl.Id, d.Def.Id, d.Def.Title, a, f));
                    ApplyStats(pl, f, a, 0, events);
                }
                break;
            }
            case DrinkEffect.BingeMore:
                foreach (var pl in alive)
                {
                    var d = DrawNonBinge(events);
                    if (d is null) continue;
                    var (a, f) = DrinkChain(d, () => DrawNonBinge(events));
                    events.Add(new DrinkRevealed(pl.Id, d.Def.Id, d.Def.Title, a, f));
                    ApplyStats(pl, f, a, 0, events);
                }
                break;
            case DrinkEffect.BingeContest:
                RunContest(alive, events);
                break;
        }
    }

    /// <summary>«Кто кого перепьёт?»: у кого больше алкоголя - забирает по монете с каждого</summary>
    private void RunContest(List<TavernPlayer> alive, List<TavernEvent> events)
    {
        var contenders = alive.ToList();
        string? winner = null;
        for (var round = 0; round < 10 && contenders.Count > 0; round++)
        {
            var scores = new Dictionary<string, int>();
            foreach (var pl in contenders)
            {
                var d = DrawDrinkDeck(events);
                if (d is null) { scores[pl.Id] = 0; continue; }
                if (d.Def.IsBinge) { _drinkDiscard.Add(d); scores[pl.Id] = 0; continue; }
                var (a, f) = DrinkChain(d, () => DrawNonBinge(events));
                scores[pl.Id] = a;
                events.Add(new DrinkRevealed(pl.Id, d.Def.Id, d.Def.Title, a, f));
                ApplyStats(pl, f, a, 0, events);
            }
            var max = scores.Values.Max();
            var top = contenders.Where(c => scores[c.Id] == max).ToList();
            if (top.Count == 1) { winner = top[0].Id; break; }
            contenders = top;
        }

        events.Add(new ContestResult(winner));
        if (winner is null) return;
        var w = GetPlayer(winner);
        foreach (var other in alive.Where(x => x.Id != winner && x.Gold > 0))
        {
            ApplyStats(other, 0, 0, -1, events);
            ApplyStats(w, 0, 0, +1, events);
        }
    }

    /// <summary>Выпивка вместе с запивонами. Попойка в роли запивона сбрасывается, берётся следующая карта</summary>
    private (int alcohol, int fortitude) DrinkChain(DrinkInstance first, Func<DrinkInstance?> next)
    {
        int a = 0, f = 0;
        var cur = first;
        while (true)
        {
            a += cur.Def.Alcohol; f += cur.Def.FortitudeDelta;
            _drinkDiscard.Add(cur);
            if (!cur.Def.Chaser) break;
            DrinkInstance? n;
            while ((n = next()) is { Def.IsBinge: true }) _drinkDiscard.Add(n);
            if (n is null) break;
            cur = n;
        }
        return (a, f);
    }

    private DrinkInstance? DrawNonBinge(List<TavernEvent> events)
    {
        DrinkInstance? d;
        while ((d = DrawDrinkDeck(events)) is { Def.IsBinge: true }) _drinkDiscard.Add(d);
        return d;
    }

    /// <summary>Верхняя карта колоды выпивки</summary>
    private DrinkInstance? DrawDrinkDeck(List<TavernEvent> events)
    {
        if (_drinkDeck.Count == 0)
        {
            if (_drinkDiscard.Count == 0) return null;
            foreach (var pl in _players.Where(x => !x.IsOut))
            {
                if (pl.Gold <= 0) continue;
                ApplyStats(pl, 0, 0, -1, events);
                TavernGold++;
            }
            events.Add(new DrinkDeckReshuffled(1));
            events.Add(new TavernGoldChanged(TavernGold));
            _drinkDeck.AddRange(_drinkDiscard);
            _drinkDiscard.Clear();
            Shuffle(_drinkDeck);
        }
        return PopDrinkDeck();
    }

    private DrinkInstance? PopDrinkDeck() => _drinkDeck.Count == 0 ? null : PopLast(_drinkDeck);

    private void ResolveEliminations(List<TavernEvent> events)
    {
        var alive = _players.Where(x => !x.IsOut).ToList();
        var passedOut = alive.Where(x => x.Alcohol >= x.Fortitude).ToList();
        var losers = new List<TavernPlayer>();

        if (passedOut.Count > 0)
        {
            Eliminate(passedOut, EliminationReason.PassedOut, events);
            losers.AddRange(passedOut);
        }
        var broke = _players.Where(x => !x.IsOut && x.Gold <= 0).ToList();
        if (broke.Count > 0)
        {
            Eliminate(broke, EliminationReason.Broke, events);
            losers.AddRange(broke);
        }
        CheckGameEnd(events, losers);
    }

    private void Eliminate(List<TavernPlayer> players, EliminationReason reason, List<TavernEvent> events)
    {
        if (reason == EliminationReason.PassedOut)
        {
            var remaining = _players.Where(x => !x.IsOut && !players.Contains(x)).ToList();
            foreach (var p in players)
            {
                var gold = p.Gold;
                var toTavern = (gold + 1) / 2;
                var other = gold - toTavern;
                if (remaining.Count > 0)
                {
                    var share = other / remaining.Count;
                    toTavern += other - share * remaining.Count;
                    foreach (var r in remaining) ApplyStats(r, 0, 0, share, events);
                }
                else toTavern += other;
                TavernGold += toTavern;
                if (gold > 0) ApplyStats(p, 0, 0, -gold, events);
            }
        }

        foreach (var p in players)
        {
            p.IsOut = true; p.OutReason = reason;
            _drinkDiscard.AddRange(p.DrinkStack); p.DrinkStack.Clear();
            events.Add(new PlayerEliminated(p.Id, reason));
        }
    }

    private void CheckGameEnd(List<TavernEvent> events, List<TavernPlayer> lastLosers)
    {
        var alive = _players.Where(x => !x.IsOut).ToList();
        if (alive.Count > 1 || IsFinished) return;
        WinnerIds = alive.Count == 1 ? [alive[0].Id] : lastLosers.Select(x => x.Id).ToList();
        Phase = TurnPhase.Finished;
        events.Add(new GameFinished(WinnerIds));
    }

    private void FinishTurnIfNeeded(List<TavernEvent> events)
    {
        if (!IsFinished && _players[_currentIndex].IsOut) EndTurn(events);
    }

    private void EndTurn(List<TavernEvent> events)
    {
        for (var i = 1; i <= _players.Count; i++)
        {
            var idx = (_currentIndex + i) % _players.Count;
            if (_players[idx].IsOut) continue;
            _currentIndex = idx;
            Phase = TurnPhase.DiscardDraw;
            events.Add(new TurnStarted(_players[idx].Id));
            return;
        }
    }

    private string? CheckTurn(string playerId, TurnPhase expected)
    {
        if (IsFinished) return "Партия уже окончена.";
        if (_stack.Count > 0) return "Сначала нужно завершить окно реакции.";
        if (playerId != CurrentPlayerId) return "Сейчас не ваш ход.";
        if (Phase != expected) return $"Сейчас нельзя это сделать: этап «{PhaseName(Phase)}».";
        return null;
    }

    private static string PhaseName(TurnPhase p) => p switch
    {
        TurnPhase.DiscardDraw => "сброс и добор",
        TurnPhase.Action => "действие",
        TurnPhase.OrderDrink => "заказ выпивки",
        TurnPhase.Drink => "кутёж",
        _ => "конец"
    };

    private bool DrawCard(TavernPlayer p, List<TavernEvent>? events)
    {
        if (p.DeckCards.Count == 0)
        {
            if (p.DiscardCards.Count == 0) return false;
            p.DeckCards.AddRange(p.DiscardCards);
            p.DiscardCards.Clear();
            Shuffle(p.DeckCards);
            events?.Add(new DeckReshuffled(p.Id));
        }
        p.HandCards.Add(PopLast(p.DeckCards));
        return true;
    }

    private void ApplyStats(TavernPlayer p, int dFort, int dAlc, int dGold, List<TavernEvent> events)
    {
        var f = Math.Clamp(p.Fortitude + dFort, 0, MaxStat) - p.Fortitude;
        var a = Math.Clamp(p.Alcohol + dAlc, 0, MaxStat) - p.Alcohol;
        var g = Math.Max(p.Gold + dGold, 0) - p.Gold;
        p.Fortitude += f; p.Alcohol += a; p.Gold += g;
        if (f != 0 || a != 0 || g != 0) events.Add(new StatsChanged(p.Id, f, a, g));
    }

    private static T PopLast<T>(List<T> list)
    {
        var item = list[^1];
        list.RemoveAt(list.Count - 1);
        return item;
    }

    private void Shuffle<T>(IList<T> list)
    {
        for (var i = list.Count - 1; i > 0; i--)
        {
            var j = _rng.Next(i + 1);
            (list[i], list[j]) = (list[j], list[i]);
        }
    }
}
