namespace RedDragonGame.Core;

/// <summary>Вид карты в раунде азартных игр.</summary>
public enum GamblingCardKind
{
    /// <summary>Обычная «азартная игра» (в т.ч. «Повышаю!», «Играете? Я с вами!» внутри раунда). Нельзя играть сразу после «Козырной руки!».</summary>
    Gambling,
    /// <summary>«Козырная рука!»: это азартная игра, но после неё перевес можно взять только «шулерством».</summary>
    Trump,
    /// <summary>«Шулерство»: можно играть после любой карты.</summary>
    Cheating
}

public abstract record GamblingEvent;
public sealed record StakePlaced(string PlayerId, int Amount) : GamblingEvent;
public sealed record StakeSkipped(string PlayerId, string Reason) : GamblingEvent;
public sealed record LeaderChanged(string? PlayerId) : GamblingEvent;
public sealed record GamblingCardPlayed(string PlayerId, GamblingCardKind Kind) : GamblingEvent;
public sealed record GamblingPassed(string PlayerId) : GamblingEvent;
public sealed record GamblingLeft(string PlayerId) : GamblingEvent;
public sealed record GamblingTurn(string PlayerId) : GamblingEvent;
/// <summary>Раунд завершён. WinnerId == null — банк целиком уходит таверне.</summary>
public sealed record GamblingEnded(string? WinnerId, int Pot) : GamblingEvent;

public sealed record GamblingResult(bool Success, string? Error, IReadOnlyList<GamblingEvent> Events)
{
    public static GamblingResult Fail(string error) => new(false, error, []);
    public static GamblingResult Ok(List<GamblingEvent> events) => new(true, null, events);
}

/// <summary>
/// Раунд азартных игр (правила: «Азартные игры»).
/// Чистая логика без сети: движок игры создаёт раунд, пересылает в него действия игроков
/// и применяет GoldDeltas/результат к настоящему золоту после окончания.
/// Окна реакции («иногда/всегда») обрабатывает движок до вызова методов раунда.
/// </summary>
public sealed class GamblingRound
{
    private readonly List<string> _order;                 // по часовой, начиная с инициатора
    private readonly Dictionary<string, int> _gold;       // копия золота участников (меняется только ставками)
    private readonly Dictionary<string, int> _startGold;
    private readonly HashSet<string> _left = new();       // вышли из раунда
    private readonly HashSet<string> _passed = new();     // спасовали после последней сыгранной карты
    private bool _trumpActive;

    public GamblingRound(string initiatorId, IReadOnlyList<string> clockwiseFromInitiator,
                         IReadOnlyDictionary<string, int> gold)
    {
        if (clockwiseFromInitiator.Count < 2 || clockwiseFromInitiator[0] != initiatorId)
            throw new ArgumentException("Порядок должен начинаться с инициатора и содержать минимум двух игроков.");
        _order = clockwiseFromInitiator.ToList();
        _gold = _order.ToDictionary(id => id, id => gold[id]);
        _startGold = new Dictionary<string, int>(_gold);
        Initiator = initiatorId;
        Leader = initiatorId;                              // инициатор считается побеждающим
        Current = NextActiveAfter(initiatorId);
    }

    public string Initiator { get; }
    /// <summary>Кто сейчас имеет перевес (null — никто).</summary>
    public string? Leader { get; private set; }
    /// <summary>Чей сейчас ход в раунде.</summary>
    public string? Current { get; private set; }
    public int Pot { get; private set; }
    public bool AntesPlaced { get; private set; }
    public bool IsFinished { get; private set; }
    public string? WinnerId { get; private set; }
    /// <summary>После «Козырной руки!»: «азартную игру» играть нельзя, только «шулерство».</summary>
    public bool OnlyCheatingAllowed => _trumpActive;
    public IReadOnlyCollection<string> ActivePlayers => _order.Where(id => !_left.Contains(id)).ToList();
    /// <summary>Сколько золота участник уже потерял на ставках в этом раунде (для движка).</summary>
    public int GoldSpent(string playerId) => _startGold[playerId] - _gold[playerId];

    /// <summary>Начальные ставки: каждый участник, не вышедший из раунда, ставит 1 золотой.</summary>
    public GamblingResult PlaceAntes()
    {
        if (AntesPlaced) return GamblingResult.Fail("Ставки уже сделаны.");
        AntesPlaced = true;
        var events = new List<GamblingEvent> { new LeaderChanged(Leader) };
        CollectStake(Initiator, 1, events);
        AfterChange(events);
        return GamblingResult.Ok(events);
    }

    /// <summary>
    /// Сыграть карту «азартной игры»/«шулерства» в свой ход: игрок получает перевес.
    /// stakeFromEachPlayer &gt; 0 для карт вроде «Повышаю!» — все участники доставляют на кон.
    /// </summary>
    public GamblingResult PlayCard(string playerId, GamblingCardKind kind, int stakeFromEachPlayer = 0)
    {
        var check = CheckTurn(playerId);
        if (check is not null) return GamblingResult.Fail(check);
        if (kind != GamblingCardKind.Cheating && _trumpActive)
            return GamblingResult.Fail("После «Козырной руки!» можно играть только «шулерство».");

        var events = new List<GamblingEvent> { new GamblingCardPlayed(playerId, kind) };
        if (stakeFromEachPlayer > 0) CollectStake(playerId, stakeFromEachPlayer, events);

        Leader = playerId;
        events.Add(new LeaderChanged(playerId));
        _trumpActive = kind == GamblingCardKind.Trump;      // «шулерство» и обычная игра снимают ограничение
        _passed.Clear();
        Current = NextActiveAfter(playerId);
        AfterChange(events);
        return GamblingResult.Ok(events);
    }

    /// <summary>Спасовать. Игрок остаётся в раунде и сыграет позже, если круг дойдёт снова.</summary>
    public GamblingResult Pass(string playerId)
    {
        var check = CheckTurn(playerId);
        if (check is not null) return GamblingResult.Fail(check);

        var events = new List<GamblingEvent> { new GamblingPassed(playerId) };
        _passed.Add(playerId);
        Current = NextActiveAfter(playerId);
        AfterChange(events);
        return GamblingResult.Ok(events);
    }

    /// <summary>
    /// Выход из раунда (по карте или вынужденный). Можно вызвать в любой момент, не только в свой ход.
    /// Золото, уже поставленное на кон, остаётся в банке.
    /// </summary>
    public GamblingResult Leave(string playerId)
    {
        if (IsFinished) return GamblingResult.Fail("Раунд уже окончен.");
        if (!_order.Contains(playerId)) return GamblingResult.Fail("Игрок не участвует в раунде.");
        if (_left.Contains(playerId)) return GamblingResult.Fail("Игрок уже вышел из раунда.");

        var events = new List<GamblingEvent> { new GamblingLeft(playerId) };
        var wasCurrent = Current == playerId;
        var next = wasCurrent ? NextActiveAfter(playerId) : Current;
        _left.Add(playerId);
        _passed.Remove(playerId);
        if (Leader == playerId)
        {
            Leader = null;                                  // перевес пропадает
            events.Add(new LeaderChanged(null));
        }
        Current = wasCurrent ? NextActiveAfter(playerId) : next;
        AfterChange(events);
        return GamblingResult.Ok(events);
    }

    /// <summary>Карта «ты выигрываешь раунд»: раунд заканчивается немедленно в пользу игрока.</summary>
    public GamblingResult WinImmediately(string playerId)
    {
        if (IsFinished) return GamblingResult.Fail("Раунд уже окончен.");
        if (_left.Contains(playerId) || !_order.Contains(playerId))
            return GamblingResult.Fail("Игрок не участвует в раунде.");
        var events = new List<GamblingEvent>();
        Finish(playerId, events);
        return GamblingResult.Ok(events);
    }

    // ---------------- внутреннее ----------------

    private string? CheckTurn(string playerId)
    {
        if (IsFinished) return "Раунд азартных игр уже окончен.";
        if (!AntesPlaced) return "Сначала нужно сделать ставки.";
        if (_left.Contains(playerId)) return "Вы вышли из раунда.";
        if (Current != playerId) return "Сейчас не ваш ход в раунде азартных игр.";
        return null;
    }

    /// <summary>
    /// Все участники (не вышедшие) ставят amount на кон. Нет золота — ставку пропускаем.
    /// Если золота нет у того, кто играет карту, на кон не ставит никто.
    /// </summary>
    private void CollectStake(string initiatorOfStake, int amount, List<GamblingEvent> events)
    {
        if (_gold[initiatorOfStake] < amount)
        {
            foreach (var id in ActivePlayers)
                events.Add(new StakeSkipped(id, "у игрока, сыгравшего карту, нет золота — ставок нет"));
            return;
        }
        foreach (var id in ActivePlayers)
        {
            if (_gold[id] < amount) { events.Add(new StakeSkipped(id, "нет золота")); continue; }
            _gold[id] -= amount;
            Pot += amount;
            events.Add(new StakePlaced(id, amount));
        }
    }

    private void AfterChange(List<GamblingEvent> events)
    {
        if (IsFinished) return;
        var active = ActivePlayers;

        if (active.Count <= 1)                               // остался один — он побеждает
        {
            Finish(active.FirstOrDefault(), events);
            return;
        }
        // все, кроме обладателя перевеса (если он есть), спасовали подряд
        var waiting = active.Where(id => id != Leader);
        if (AntesPlaced && waiting.All(_passed.Contains))
        {
            Finish(Leader, events);                          // Leader == null → банк таверне
            return;
        }
        if (Current is not null) events.Add(new GamblingTurn(Current));
    }

    private void Finish(string? winner, List<GamblingEvent> events)
    {
        IsFinished = true;
        WinnerId = winner;
        Current = null;
        events.Add(new GamblingEnded(winner, Pot));
    }

    private string? NextActiveAfter(string playerId)
    {
        var start = _order.IndexOf(playerId);
        for (var i = 1; i <= _order.Count; i++)
        {
            var id = _order[(start + i) % _order.Count];
            if (!_left.Contains(id)) return id;
        }
        return null;
    }
}
