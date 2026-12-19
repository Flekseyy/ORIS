using RedDragonGame.Core.Enum_s;
using RedDragonGame.Core.Event_s;
using RedDragonGame.Core.Tavern;
using RedDragonGame.Protocol;
using RedDragonGame.Protocol.Mapping;
using RedDragonGame.Protocol.Messages;

namespace RedDragonGame.Server;

public sealed class GameSession(CardCatalog catalog, int minPlayersToStart = 4)
{
    private const int MaxPlayers = 4;
    private const string ServerVersion = "1.0.0";

    private readonly List<ClientSession> _clients = new();
    private readonly SemaphoreSlim _gate = new(1, 1);
    private TavernEngine? _engine;
    
    public async Task<bool> JoinAsync(ClientSession client)
    {
        await _gate.WaitAsync();
        try
        {
            string? reject = null;
            if (_engine is not null) reject = "Игра уже идёт. Подождите окончания партии.";
            else if (_clients.Count >= MaxPlayers) reject = "В лобби нет свободных мест.";
            else if (_clients.Any(c => string.Equals(c.Name, client.Name, StringComparison.OrdinalIgnoreCase)))
                reject = "Игрок с таким именем уже в лобби.";

            if (reject is not null)
            {
                await SendErrorAsync(client, 5, reject);
                return false;
            }

            _clients.Add(client);
            await SendToAsync(client, new WelcomeMessage { PlayerId = client.Id, ServerVersion = ServerVersion });
            await BroadcastLobbyAsync();
            return true;
        }
        finally { _gate.Release(); }
    }

    public async Task LeaveAsync(ClientSession client)
    {
        await _gate.WaitAsync();
        try
        {
            if (!_clients.Remove(client)) return;

            if (_engine is not null && client.IsInGame)
            {
                var result = _engine.RemovePlayer(client.Id);
                if (result.Success)
                    await BroadcastUpdateAsync(result.Events, extra: [client]);
                if (_engine is not null && !_clients.Any(c => c.IsInGame)) ResetToLobby();
            }
            else
            {
                await BroadcastLobbyAsync();
            }
        }
        finally { _gate.Release(); }
    }

    public async Task HandleChooseCharacterAsync(ClientSession client, ChooseCharacterMessage msg)
    {
        await _gate.WaitAsync();
        try
        {
            if (_engine is not null) { await SendErrorAsync(client, 6, "Персонажа нельзя менять во время партии."); return; }
            if (!Enum.TryParse<CharacterId>(msg.CharacterId, ignoreCase: true, out var character)
                || !catalog.Characters.ContainsKey(character))
            {
                await SendErrorAsync(client, 6, "Такого персонажа нет.");
                return;
            }
            var owner = _clients.FirstOrDefault(c => c.Character == character && c != client);
            if (owner is not null) { await SendErrorAsync(client, 6, $"Персонажа уже выбрал {owner.Name}."); return; }

            client.Character = character;
            client.IsReady = false; 
            await BroadcastLobbyAsync();
        }
        finally { _gate.Release(); }
    }

    public async Task HandleReadyAsync(ClientSession client, ReadyMessage msg)
    {
        await _gate.WaitAsync();
        try
        {
            if (_engine is not null) return;
            if (msg.IsReady && client.Character is null)
            {
                await SendErrorAsync(client, 7, "Сначала выберите персонажа.");
                await BroadcastLobbyAsync();
                return;
            }
            if (client.IsReady == msg.IsReady) return;

            client.IsReady = msg.IsReady;
            await BroadcastLobbyAsync();
            await TryStartGameAsync();
        }
        finally { _gate.Release(); }
    }

    private async Task TryStartGameAsync()
    {
        if (_engine is not null) return;
        if (_clients.Count < minPlayersToStart || _clients.Any(c => !c.IsReady || c.Character is null)) return;

        var players = _clients.ToList();
        foreach (var c in players) c.IsInGame = true;
        _engine = new TavernEngine(players.Select(c => (c.Id, c.Character!.Value)).ToList(), catalog, Random.Shared);

        await BroadcastAsync(new GameStartedMessage());
        await BroadcastUpdateAsync(_engine.StartEvents());
    }

    public async Task HandleGameMessageAsync(ClientSession client, PacketType type, object message)
    {
        await _gate.WaitAsync();
        try
        {
            if (_engine is null || !client.IsInGame)
            {
                await SendErrorAsync(client, 1, "Игра ещё не началась.");
                return;
            }

            var e = _engine;
            TavernResult result;
            switch (type)
            {
                case PacketType.Discard:
                    result = e.DiscardAndDraw(client.Id, ((DiscardMessage)message).CardIds);
                    break;
                case PacketType.PlayCard:
                    result = PlayCard(e, client, (PlayCardMessage)message);
                    break;
                case PacketType.Respond:
                    result = Respond(e, client, (RespondMessage)message);
                    break;
                case PacketType.OrderDrink:
                    result = e.OrderDrink(client.Id, ((OrderDrinkMessage)message).TargetId);
                    break;
                case PacketType.Skip:
                    result = e.Phase == TurnPhase.Action
                        ? e.SkipAction(client.Id)
                        : TavernResult.Fail("Пропустить можно только этап действия.");
                    break;
                case PacketType.Drink:
                    result = e.Drink(client.Id);
                    break;
                default:
                    result = TavernResult.Fail("Неизвестный тип сообщения.");
                    break;
            }

            if (!result.Success)
            {
                await SendErrorAsync(client, 2, result.Error ?? "Ошибка хода.");
                return;
            }
            await BroadcastUpdateAsync(result.Events);
        }
        finally { _gate.Release(); }
    }

    private static TavernResult PlayCard(TavernEngine e, ClientSession c, PlayCardMessage m) =>
        e.PlayCard(c.Id, m.CardId, string.IsNullOrEmpty(m.TargetId) ? null : m.TargetId, m.ExtraTargets);

    private static TavernResult Respond(TavernEngine e, ClientSession c, RespondMessage m) =>
        m.CardId == 0
            ? e.PassReaction(c.Id)
            : e.PlayReaction(c.Id, m.CardId, m.Mode, string.IsNullOrEmpty(m.TargetId) ? null : m.TargetId);

    private async Task BroadcastUpdateAsync(IReadOnlyList<TavernEvent> events, IEnumerable<ClientSession>? extra = null)
    {
        var engine = _engine!;
        var recipients = _clients.Concat(extra ?? []).Distinct().ToList();

        if (events.Count > 0)
            await BroadcastAsync(TavernMapper.ToEventsMessage(events), recipients);

        var finished = events.OfType<GameFinished>().FirstOrDefault();
        if (finished is not null)
        {
            var names = recipients.ToDictionary(c => c.Id, c => c.Name);
            await BroadcastAsync(new GameOverMessage
            {
                WinnerIds = finished.WinnerIds.ToList(),
                WinnerNames = finished.WinnerIds.Select(id => names.GetValueOrDefault(id, id)).ToList()
            }, recipients);
            ResetToLobby();
            await BroadcastLobbyAsync();
            return;
        }

        var nameMap = recipients.ToDictionary(c => c.Id, c => c.Name);
        var snapshot = TavernMapper.ToSnapshot(engine, p => nameMap.GetValueOrDefault(p.Id, p.Id));
        foreach (var c in _clients.Where(c => c.IsInGame))
        {
            var player = engine.Players.FirstOrDefault(p => p.Id == c.Id);
            if (player is null) continue;
            await SendToAsync(c, TavernMapper.ToHandMessage(player));
            await SendToAsync(c, snapshot);
            await SendToAsync(c, TavernMapper.ToPrompt(engine, c.Id));
        }
    }

    private void ResetToLobby()
    {
        _engine = null;
        foreach (var c in _clients) { c.IsInGame = false; c.IsReady = false; }
    }

    private async Task BroadcastLobbyAsync()
    {
        var taken = _clients.Where(c => c.Character is not null).ToDictionary(c => c.Character!.Value, c => c.Id);
        await BroadcastAsync(TavernMapper.ToCharacters(catalog, taken));
        await BroadcastAsync(new LobbyMessage
        {
            Players = _clients.Select(c => new Protocol.DTO_s.LobbyPlayerInfo
            {
                Id = c.Id, Name = c.Name, Ready = c.IsReady, CharacterId = c.Character?.ToString() ?? string.Empty
            }).ToList()
        });
    }

    private Task SendErrorAsync(ClientSession client, int code, string text)
        => SendToAsync(client, new ErrorMessage { Code = code, Text = text });

    private async Task SendToAsync<T>(ClientSession client, T message) where T : class
    {
        try { await client.Connection.SendAsync(message); }
        catch (Exception ex) when (ex is ProtocolException or IOException or ObjectDisposedException or System.Net.Sockets.SocketException)
        {
            // клиент отвалился
        }
    }

    private Task BroadcastAsync<T>(T message) where T : class => BroadcastAsync(message, _clients);

    private async Task BroadcastAsync<T>(T message, IEnumerable<ClientSession> clients) where T : class
    {
        foreach (var c in clients.ToList()) await SendToAsync(c, message);
    }
}
