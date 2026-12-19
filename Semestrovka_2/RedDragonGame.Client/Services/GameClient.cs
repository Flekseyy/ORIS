
using System.Net.Sockets;
using RedDragonGame.Protocol;
using RedDragonGame.Protocol.Messages;

namespace RedDragonGame.Client.Services;

public sealed class GameClient : IAsyncDisposable
{
    private PacketConnection? _connection;
    private Task? _receiveLoop;
    private CancellationTokenSource? _cts;

    public string MyPlayerId { get; private set; } = string.Empty;
    public bool IsConnected => _connection is not null;

    public event Action<WelcomeMessage>? WelcomeReceived;
    public event Action<LobbyMessage>? LobbyReceived;
    public event Action<GameStartedMessage>? GameStartedReceived;
    public event Action<HandMessage>? HandReceived;
    public event Action<SnapshotMessage>? SnapshotReceived;
    public event Action<EventsMessage>? EventsReceived;
    public event Action<ErrorMessage>? ErrorReceived;
    public event Action<GameOverMessage>? GameOverReceived;
    public event Action<CharactersMessage>? CharactersReceived;
    public event Action<PromptMessage>? PromptReceived;
    public event Action? Disconnected;

    public async Task ConnectAsync(string host, int port, string name, string email, CancellationToken ct = default)
    {
        _cts = new CancellationTokenSource();

        var tcpClient = new TcpClient();
        await tcpClient.ConnectAsync(host, port, ct);
    
        _connection = await PacketConnection.ConnectWithEcdhAsync(tcpClient, ct);
        await _connection.SendAsync(new JoinMessage { Name = name, Email = email }, ct);
    
        _receiveLoop = Task.Run(() => ReceiveLoopAsync(_cts.Token), _cts.Token);
    }
    public Task SetReadyAsync(bool ready) =>
        SendAsync(new ReadyMessage { IsReady = ready });

    public Task DiscardAsync(List<int> cardIds) =>
        SendAsync(new DiscardMessage { CardIds = cardIds });

    public Task ChooseCharacterAsync(string characterId) =>
        SendAsync(new ChooseCharacterMessage { CharacterId = characterId });

    /// <summary>Сыграть карту с руки (cardId — уникальный номер карты из HandMessage).</summary>
    public Task PlayCardAsync(int cardId, string targetId = "", List<string>? extraTargets = null) =>
        SendAsync(new PlayCardMessage { CardId = cardId, TargetId = targetId, ExtraTargets = extraTargets ?? [] });

    /// <summary>Ответ в окне реакции: cardId = 0 — отказаться, иначе сыграть карту «Всегда».</summary>
    public Task RespondAsync(int cardId = 0, int mode = 0, string targetId = "") =>
        SendAsync(new RespondMessage { CardId = cardId, Mode = mode, TargetId = targetId });

    public Task OrderDrinkAsync(string targetId) =>
        SendAsync(new OrderDrinkMessage { TargetId = targetId });

    public Task SkipAsync() =>
        SendAsync(new SkipMessage());

    public Task DrinkAsync() =>
        SendAsync(new DrinkMessage());

    private async Task SendAsync<T>(T message) where T : class
    {
        if (_connection is null)
            throw new InvalidOperationException("Нет соединения с сервером.");
        await _connection.SendAsync(message);
    }

    private async Task ReceiveLoopAsync(CancellationToken ct)
    {
        try
        {
            while (!ct.IsCancellationRequested && _connection is not null)
            {
                var received = await _connection.ReceiveAnyAsync(ct);
                if (received is null) break; // EOF

                var (type, message) = received.Value;
                switch (type)
                {
                    case PacketType.Welcome:
                        var w = (WelcomeMessage)message;
                        MyPlayerId = w.PlayerId;
                        WelcomeReceived?.Invoke(w);
                        break;
                    case PacketType.Lobby:
                        LobbyReceived?.Invoke((LobbyMessage)message);
                        break;
                    case PacketType.GameStarted:
                        GameStartedReceived?.Invoke((GameStartedMessage)message);
                        break;
                    case PacketType.Hand:
                        HandReceived?.Invoke((HandMessage)message);
                        break;
                    case PacketType.Snapshot:
                        SnapshotReceived?.Invoke((SnapshotMessage)message);
                        break;
                    case PacketType.Events:
                        EventsReceived?.Invoke((EventsMessage)message);
                        break;
                    case PacketType.Error:
                        ErrorReceived?.Invoke((ErrorMessage)message);
                        break;
                    case PacketType.GameOver:
                        GameOverReceived?.Invoke((GameOverMessage)message);
                        break;
                    case PacketType.Characters:
                        CharactersReceived?.Invoke((CharactersMessage)message);
                        break;
                    case PacketType.Prompt:
                        PromptReceived?.Invoke((PromptMessage)message);
                        break;
                }
            }
        }
        catch (ProtocolException) { /* разрыв соединения */ }
        catch (OperationCanceledException) { /* штатно */ }
        finally
        {
            Disconnected?.Invoke();
        }
    }

    public async ValueTask DisposeAsync()
    {
        _cts?.Cancel();
        if (_receiveLoop is not null)
        {
            try { await _receiveLoop; } catch { /* ignore */ }
        }
        if (_connection is not null)
            await _connection.DisposeAsync();
        _connection = null;
    }
}
