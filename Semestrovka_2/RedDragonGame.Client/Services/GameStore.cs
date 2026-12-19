using Microsoft.JSInterop;
using RedDragonGame.Protocol.DTO_s;
using RedDragonGame.Protocol.Messages;

namespace RedDragonGame.Client.Services;

public enum Screen { Login, Lobby, Table }

/// <summary>Кнопка в окне реакции: чем можно ответить прямо сейчас.</summary>
public sealed record ReactionButton(CardInfo Card, ReactionOptionInfo Option, string Label);

/// <summary>Что показывать на панели действий в текущий момент.</summary>
public sealed class PanelState
{
    public string Status { get; set; } = string.Empty;
    public string MainText { get; set; } = string.Empty;
    public bool MainVisible { get; set; }
    public string SecondaryText { get; set; } = string.Empty;
    public bool SecondaryVisible { get; set; }
    public List<ReactionButton> Reactions { get; } = new();
}

/// <summary>
/// Всё состояние клиента и логика интерфейса. Компоненты Blazor только рисуют это состояние.
/// Один экземпляр на окно (Scoped). События сети приходят из фонового потока,
/// поэтому любые изменения состояния идут через Dispatch (поток интерфейса Blazor).
/// </summary>
public sealed class GameStore(IJSRuntime js) : IAsyncDisposable
{
    private GameClient? _client;
    private readonly SemaphoreSlim _fxGate = new(1, 1);

    /// <summary>Выставляет корневой компонент: выполняет действие в потоке интерфейса.</summary>
    public Action<Action> Dispatch { get; set; } = a => a();
    public event Action? Changed;

    // ---------- состояние ----------
    public Screen Screen { get; private set; } = Screen.Login;
    public string MyId { get; private set; } = string.Empty;
    public string MyName { get; private set; } = string.Empty;
    public string? Error { get; private set; }
    public string Hint { get; private set; } = string.Empty;
    public string? WinnerText { get; private set; }

    public List<CharacterDto> Characters { get; private set; } = new();
    public List<LobbyPlayerInfo> LobbyPlayers { get; private set; } = new();
    public bool MyReady { get; private set; }

    public SnapshotMessage? Snap { get; private set; }
    public PromptMessage Prompt { get; private set; } = new();
    public List<CardInfo> Hand { get; private set; } = new();
    public HashSet<int> Selected { get; } = new();
    public CardInfo? Viewed { get; private set; }
    public string TargetId { get; private set; } = string.Empty;

    public List<string> Log { get; } = new();      
    public string TableDefId { get; private set; } = string.Empty;
    public string TableTitle { get; private set; } = string.Empty;
    public string DiscardDefId { get; private set; } = string.Empty;
    public int DiscardCount { get; private set; }

    private readonly Dictionary<string, string> _names = new();
    
    public bool Pending => Snap is not null && !string.IsNullOrEmpty(Snap.PendingKind);
    public bool MyTurn => Snap is not null && Snap.CurrentPlayerId == MyId;
    public bool IAmActing => Snap is not null && Snap.ActingPlayerId == MyId;
    public string Phase => Snap?.Phase ?? string.Empty;
    public PlayerInfo? Me => Snap?.Players.FirstOrDefault(p => p.Id == MyId);

    public string MyCharacterId =>
        Me?.CharacterId ?? Characters.FirstOrDefault(c => c.TakenBy == MyId)?.Id ?? string.Empty;
    public string MyCharacterName =>
        Me?.CharacterName ?? Characters.FirstOrDefault(c => c.TakenBy == MyId)?.Name ?? "Персонаж не выбран";

    public string Name(string id) => string.IsNullOrEmpty(id) ? string.Empty : _names.GetValueOrDefault(id, "?");

    /// <summary>Соперники по часовой стрелке, начиная с того, кто ходит после меня. Порядок задаёт сервер.</summary>
    public List<PlayerInfo> Opponents
    {
        get
        {
            var list = new List<PlayerInfo>();
            if (Snap is null) return list;
            var players = Snap.Players;
            var me = Math.Max(players.FindIndex(p => p.Id == MyId), 0);
            for (var i = 1; i < players.Count; i++) list.Add(players[(me + i) % players.Count]);
            return list;
        }
    }

    /// <summary>Идёт выбор цели: игроку нужно нажать на соперника.</summary>
    public bool SelectingTarget { get; private set; }
    
    public async Task ConnectAsync(string host, string name, string email)
    {
        Error = null;
        if (string.IsNullOrWhiteSpace(name)) { Error = "Введите имя"; Changed?.Invoke(); return; }
        if (!email.Contains('@') || !email.Contains('.')) { Error = "Введите корректный email"; Changed?.Invoke(); return; }
        if (string.IsNullOrWhiteSpace(host)) host = "127.0.0.1";

        try
        {
            if (_client is not null) await _client.DisposeAsync();
            Reset();
            var c = new GameClient();
            _client = c;
            c.WelcomeReceived += m => Dispatch(() => { MyId = m.PlayerId; });
            c.CharactersReceived += m => Dispatch(() => { Characters = m.Characters; Notify(); });
            c.LobbyReceived += m => Dispatch(() => OnLobby(m));
            c.GameStartedReceived += _ => Dispatch(OnGameStarted);
            c.HandReceived += m => Dispatch(() => OnHand(m));
            c.SnapshotReceived += m => Dispatch(() => OnSnapshot(m));
            c.PromptReceived += m => Dispatch(() => { Prompt = m; Notify(); });
            c.EventsReceived += m => Dispatch(() => OnEvents(m));
            c.ErrorReceived += m => Dispatch(() => { AddLog("⚠ " + m.Text); Hint = "⚠ " + m.Text; Error = m.Text; Notify(); });
            c.GameOverReceived += m => Dispatch(() => OnGameOver(m));
            c.Disconnected += () => Dispatch(OnDisconnected);
            
            await c.ConnectAsync(host.Trim(), 8888, name.Trim(), email.Trim());
            MyName = name.Trim();
            Screen = Screen.Lobby;
        }
        catch (Exception ex)
        {
            Error = "Не удалось подключиться: " + ex.Message;
        }
        Changed?.Invoke();
    }

    private void Reset()
    {
        _names.Clear(); Characters = new(); LobbyPlayers = new(); Hand = new(); Selected.Clear(); Log.Clear();
        Snap = null; Prompt = new(); TargetId = string.Empty; Hint = string.Empty; Viewed = null;
        TableDefId = TableTitle = DiscardDefId = string.Empty; DiscardCount = 0;
        MyReady = false; WinnerText = null; SelectingTarget = false;
    }

    private void OnDisconnected()
    {
        Error = Error ?? "Соединение закрыто";
        Screen = Screen.Login;
        MyId = string.Empty;
        WinnerText = null;
        Notify();
    }

    private void Notify() => Changed?.Invoke();
    
    private void OnLobby(LobbyMessage m)
    {
        foreach (var p in m.Players) _names[p.Id] = p.Name;
        LobbyPlayers = m.Players;
        MyReady = m.Players.FirstOrDefault(p => p.Id == MyId)?.Ready ?? false;
        Notify();
    }

    public Task ChooseCharacterAsync(string id) => SafeAsync(() => _client!.ChooseCharacterAsync(id));
    public Task ToggleReadyAsync() => SafeAsync(() => _client!.SetReadyAsync(!MyReady));
    public bool CanReady => Characters.Any(c => c.TakenBy == MyId && !string.IsNullOrEmpty(MyId));

    private void OnGameStarted()
    {
        Log.Clear(); AddLog("Игра началась!");
        Screen = Screen.Table; WinnerText = null;
        TableDefId = TableTitle = DiscardDefId = string.Empty; DiscardCount = 0;
        Notify();
    }

    public void BackToLobby()
    {
        WinnerText = null; Snap = null; Hand = new(); Selected.Clear(); TargetId = string.Empty;
        Prompt = new(); Hint = string.Empty; MyReady = false; Screen = Screen.Lobby;
        Notify();
    }

    private void OnGameOver(GameOverMessage m)
    {
        WinnerText = m.WinnerNames.Count > 1
            ? $"Ничья!\n{string.Join(", ", m.WinnerNames)}"
            : $"Победил {m.WinnerNames.FirstOrDefault() ?? "?"}!";
        Notify();
    }
    
    private void OnHand(HandMessage m)
    {
        Hand = m.Cards;
        Selected.IntersectWith(m.Cards.Select(c => c.Id));
        if (Viewed is not null && Hand.All(c => c.Id != Viewed.Id)) Viewed = null;
        Notify();
    }

    private void OnSnapshot(SnapshotMessage m)
    {
        Snap = m;
        foreach (var p in m.Players) _names[p.Id] = p.Name;
        if (!string.IsNullOrEmpty(TargetId) && m.Players.FirstOrDefault(p => p.Id == TargetId)?.IsOut != false) TargetId = string.Empty;
        Hint = string.Empty;
        SelectingTarget = false;

        if (Pending && !string.IsNullOrEmpty(m.PendingDefId) && TableDefId != m.PendingDefId && !_fxBusy)
        {
            TableDefId = m.PendingDefId; TableTitle = m.PendingTitle;
        }
        Notify();
        if (!Pending && TableDefId.Length > 0) _ = RetireTableCardAsync();
    }

    public void SelectTarget(string id)
    {
        if (Snap is null || id == MyId) return;
        var p = Snap.Players.FirstOrDefault(x => x.Id == id);
        if (p is null || p.IsOut) return;
        TargetId = TargetId == id ? string.Empty : id;
        if (!string.IsNullOrEmpty(TargetId)) { SelectingTarget = false; Hint = string.Empty; }
        Notify();
    }

    public void CardClick(int uid)
    {
        var card = Hand.FirstOrDefault(c => c.Id == uid);
        if (card is null) return;
        var again = Viewed?.Id == uid;
        if (!Pending && MyTurn)
        {
            if (Phase == "DiscardDraw")
            {
                if (!Selected.Remove(uid)) Selected.Add(uid);
            }
            else if (Phase == "Action")
            {
                var was = Selected.Contains(uid);
                Selected.Clear();
                if (!was) Selected.Add(uid);
            }
        }
        Viewed = again && !Selected.Contains(uid) ? null : card;
        Notify();
    }

    public static bool NeedsTarget(CardInfo c) => c.Text.Contains("ыбранн", StringComparison.OrdinalIgnoreCase);

    public static string KindLabel(string kind) => kind switch
    {
        "Action" => "Действие", "Event" => "Событие", "Always" => "Всегда", "Gamble" => "Игра", "Cheat" => "Обман", _ => kind
    };

    private static string[] ModeTexts(CardInfo c) =>
        c.Text.Split(" ИЛИ ", StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

    /// <summary>Карты, которыми можно ответить (подсвечиваются в веере).</summary>
    public HashSet<int> PlayableUids =>
        Pending && IAmActing ? Prompt.Options.Select(o => o.CardId).ToHashSet() : new HashSet<int>();

    public PanelState GetControls()
    {
        var c = new PanelState();
        if (Snap is null) return c;

        if (Pending)
        {
            if (IAmActing)
            {
                var info = Prompt.HasDrink
                    ? $"Вам выпало: {Prompt.DrinkTitle} (🍺 +{Prompt.DrinkAlcohol}, ❤ {Prompt.DrinkFortitude:+#;-#;0}). "
                    : string.Empty;
                c.Status = info + "Можно ответить картой";
                foreach (var opt in Prompt.Options)
                {
                    var card = Hand.FirstOrDefault(h => h.Id == opt.CardId);
                    if (card is null) continue;
                    var modes = ModeTexts(card);
                    var label = modes.Length > 1 && opt.Mode < modes.Length ? $"{card.Title}: {modes[opt.Mode]}" : card.Title;
                    c.Reactions.Add(new ReactionButton(card, opt, label));
                }
                c.SecondaryText = Prompt.HasDrink ? "Выпить без ответа" : "Не отвечать";
                c.SecondaryVisible = true;
            }
            else c.Status = $"Ждём ответа: {Name(Snap.ActingPlayerId)}";
        }
        else if (!MyTurn) c.Status = $"Ходит {Name(Snap.CurrentPlayerId)}";
        else if (IAmActing)
        {
            switch (Phase)
            {
                case "DiscardDraw":
                    c.Status = "Ваш ход: сбросьте лишнее и возьмите карты";
                    c.MainText = Selected.Count == 0 ? "Добрать до 7" : $"Сбросить {Selected.Count} и добрать";
                    c.MainVisible = true;
                    break;
                case "Action":
                    c.Status = "Сыграйте карту «Действие»/«Событие» или пропустите";
                    c.MainText = "Сыграть карту";
                    c.MainVisible = Selected.Count > 0;
                    c.SecondaryText = "Пропустить действие"; c.SecondaryVisible = true;
                    break;
                case "OrderDrink":
                    c.Status = "Закажите выпивку другому игроку";
                    c.MainText = TargetId.Length == 0 ? "Заказать выпивку…" : $"Заказать для {Name(TargetId)}";
                    c.MainVisible = true;
                    break;
                case "Drink":
                    c.Status = "Выпейте верхнюю карту «Выпей меня!»";
                    c.MainText = "Выпить 🍺"; c.MainVisible = true;
                    break;
            }
        }
        if (!string.IsNullOrEmpty(Hint)) c.Status = Hint;
        return c;
    }

    private bool RequireTarget()
    {
        if (TargetId.Length > 0) return true;
        SelectingTarget = true;
        Hint = "Выберите цель: нажмите на соперника";
        Notify();
        return false;
    }

    public async Task MainActionAsync()
    {
        if (_client is null || Snap is null) return;
        switch (Phase)
        {
            case "DiscardDraw":
                await SafeAsync(() => _client.DiscardAsync(Selected.ToList()));
                Selected.Clear();
                break;
            case "Action":
                var card = Hand.FirstOrDefault(c => Selected.Contains(c.Id));
                if (card is null) return;
                if (card.Kind == "Always") { Hint = "Эту карту играют только в ответ на чужое действие"; Notify(); return; }
                var t = string.Empty;
                if (NeedsTarget(card)) { if (!RequireTarget()) return; t = TargetId; }
                await SafeAsync(() => _client.PlayCardAsync(card.Id, t));
                Selected.Clear();
                break;
            case "OrderDrink":
                if (!RequireTarget()) return;
                var target = TargetId;
                await SafeAsync(() => _client.OrderDrinkAsync(target));
                break;
            case "Drink":
                await SafeAsync(() => _client.DrinkAsync());
                break;
        }
    }

    public async Task SecondaryAsync()
    {
        if (_client is null) return;
        if (Pending) await SafeAsync(() => _client.RespondAsync(0));
        else if (Phase == "Action") await SafeAsync(() => _client.SkipAsync());
    }

    public async Task RespondAsync(ReactionButton r)
    {
        if (_client is null) return;
        var t = string.Empty;
        if (r.Option.NeedsTarget) { if (!RequireTarget()) return; t = TargetId; }
        await SafeAsync(() => _client.RespondAsync(r.Option.CardId, r.Option.Mode, t));
    }

    private async Task SafeAsync(Func<Task> action)
    {
        try { await action(); }
        catch (Exception ex) { AddLog("⚠ " + ex.Message); Notify(); }
    }
    

    private void AddLog(string text)
    {
        if (string.IsNullOrEmpty(text)) return;
        Log.Add(text);
        if (Log.Count > 80) Log.RemoveAt(0);
    }

    private void OnEvents(EventsMessage m)
    {
        foreach (var e in m.Items) AddLog(Describe(e));
        Notify();
        _ = RunFxAsync(m.Items);
    }

    private volatile bool _fxBusy;

    private Task OnUi(Action a)
    {
        var tcs = new TaskCompletionSource();
        Dispatch(() => { try { a(); Changed?.Invoke(); } finally { tcs.SetResult(); } });
        return tcs.Task;
    }

    private static string Seat(string id) => "seat-" + id;
    private static string Img(string defId) => $"images/{defId}.png";

    /// <summary>Анимации идут строго по очереди, интерфейс при этом не блокируется.</summary>
    private async Task RunFxAsync(List<EventInfo> events)
    {
        await _fxGate.WaitAsync();
        _fxBusy = true;
        try
        {
            foreach (var e in events)
            {
                switch (e.Kind)
                {
                    case "CardPlayed":
                    case "ReactionPlayed":
                        if (TableDefId.Length > 0) await OnUi(() => { DiscardDefId = TableDefId; DiscardCount++; });
                        await js.InvokeVoidAsync("fx.fly", Seat(e.ActorId), "table-slot", Img(e.DefId), 650, 80, 115);
                        await OnUi(() => { TableDefId = e.DefId; TableTitle = e.Title; });
                        await js.InvokeVoidAsync("fx.pulse", "table-slot");
                        break;
                    case "DrinkOrdered":
                        await js.InvokeVoidAsync("fx.fly", "deck-pile", Seat(e.TargetId), "emoji:🍺", 600, 50, 50);
                        await js.InvokeVoidAsync("fx.pulse", Seat(e.TargetId));
                        break;
                    case "DrinkRevealed":
                        await js.InvokeVoidAsync("fx.fly", Seat(e.ActorId), Seat(e.ActorId), "emoji:🍺", 500, 60, 60);
                        await js.InvokeVoidAsync("fx.pulse", Seat(e.ActorId));
                        break;
                    case "StatsChanged" when e.FortitudeDelta < 0 || e.AlcoholDelta > 0:
                        await js.InvokeVoidAsync("fx.shake", Seat(e.ActorId));
                        break;
                    case "PlayerEliminated":
                        await js.InvokeVoidAsync("fx.shake", Seat(e.ActorId), 18);
                        break;
                }
            }
        }
        catch (JSException) { /* анимация не критична */ }
        catch (TaskCanceledException) { }
        finally { _fxBusy = false; _fxGate.Release(); }
    }

    /// <summary>Когда окно реакции закрылось, сыгранная карта улетает со стола в сброс</summary>
    private async Task RetireTableCardAsync()
    {
        await _fxGate.WaitAsync();
        try
        {
            if (Pending || TableDefId.Length == 0) return;
            var def = TableDefId;
            await js.InvokeVoidAsync("fx.fly", "table-slot", "discard-slot", Img(def), 550, 80, 115);
            await OnUi(() => { DiscardDefId = def; DiscardCount++; TableDefId = string.Empty; TableTitle = string.Empty; });
        }
        catch (JSException) { await OnUi(() => { TableDefId = string.Empty; }); }
        catch (TaskCanceledException) { }
        finally { _fxGate.Release(); }
    }

    private string Describe(EventInfo e) => e.Kind switch
    {
        "TurnStarted" => $"— Ход: {Name(e.ActorId)}",
        "CardsDiscarded" => $"{Name(e.ActorId)} сбросил карт: {e.Count}",
        "CardsDrawn" => $"{Name(e.ActorId)} взял карт: {e.Count}",
        "DeckReshuffled" => $"{Name(e.ActorId)} перемешал свою колоду",
        "DrinkOrdered" => $"{Name(e.ActorId)} заказал выпивку для {Name(e.TargetId)}",
        "DrinkDeckReshuffled" => $"Колода выпивки пуста: каждый платит по {e.Count} в таверну",
        "DrinkRevealed" => $"{Name(e.ActorId)} пьёт «{e.DrinkTitle}» (🍺 +{e.AlcoholDelta}, ❤ {e.FortitudeDelta:+#;-#;0})",
        "Sobered" => $"{Name(e.ActorId)} трезвеет на {e.Count}",
        "StatsChanged" => $"{Name(e.ActorId)}: ❤ {e.FortitudeDelta:+#;-#;0}, 🍺 {e.AlcoholDelta:+#;-#;0}, 🪙 {e.GoldDelta:+#;-#;0}",
        "ContestResult" => string.IsNullOrEmpty(e.WinnerId) ? "Состязание: ничья" : $"Состязание выиграл {Name(e.WinnerId)}",
        "PlayerEliminated" => $"💀 {Name(e.ActorId)} выбывает ({(e.Reason == "Broke" ? "без золота" : "отключился")})",
        "TavernGoldChanged" => $"Золото таверны: {e.Count}",
        "CardPlayed" => $"{Name(e.ActorId)} играет «{e.Title}»" + (string.IsNullOrEmpty(e.TargetId) ? "" : $" → {Name(e.TargetId)}"),
        "ReactionPlayed" => $"{Name(e.ActorId)} отвечает «{e.Title}»",
        "ReactionPassed" => $"{Name(e.ActorId)} не отвечает",
        "EffectIgnored" => $"{Name(e.ActorId)} игнорирует эффект «{e.Title}»",
        "EffectCancelled" => $"Отменено: «{e.Title}»",
        "DrinkPassed" => $"{Name(e.ActorId)} передал выпивку игроку {Name(e.TargetId)}",
        _ => string.Empty
    };

    public async ValueTask DisposeAsync()
    {
        if (_client is not null) await _client.DisposeAsync();
        _client = null;
    }
}
