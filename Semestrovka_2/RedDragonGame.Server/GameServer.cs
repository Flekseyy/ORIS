
using System.Net;
using System.Net.Sockets;
using RedDragonGame.Core.Tavern;
using RedDragonGame.Protocol;
using RedDragonGame.Protocol.Messages;

namespace RedDragonGame.Server;

/// <summary>
/// TCP-сервер. Принимает подключения и запускает обработку клиентов
/// </summary>
public sealed class GameServer(CardCatalog catalog, int port = 8888, byte[]? key = null, int minPlayers = 4)
{
    private readonly GameSession _session = new(catalog, minPlayers);
    private readonly List<Task> _handlers = [];
    private readonly CancellationTokenSource _cts = new();

    public async Task RunAsync(CancellationToken externalCt = default)
    {
        var listener = new TcpListener(IPAddress.Any, port);
        listener.Start();
        Console.WriteLine($"Сервер запущен на порту {port}. Ожидание подключений...");

        using var linkedCts = CancellationTokenSource.CreateLinkedTokenSource(
            externalCt, _cts.Token);

        try
        {
            while (!linkedCts.Token.IsCancellationRequested)
            {
                var tcpClient = await listener.AcceptTcpClientAsync(linkedCts.Token);
                _ = Task.Run(() => HandleClientAsync(tcpClient, linkedCts.Token));
            }
        }
        catch (OperationCanceledException)
        {
            // Штатное завершение
        }
        finally
        {
            listener.Stop();
            lock (_handlers)
            {
                Task.WhenAll(_handlers).ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
            }
        }
    }

    private async Task HandleClientAsync(TcpClient tcpClient, CancellationToken ct)
    {
        PacketConnection? connection = null;
        try
        {
            connection = await PacketConnection.AcceptWithEcdhAsync(tcpClient, ct);
            
            var join = await connection.ReceiveAsync<JoinMessage>(ct);
            if (join is null || string.IsNullOrWhiteSpace(join.Name))
            {
                Console.WriteLine("Клиент отключился до отправки имени.");
                await connection.DisposeAsync();
                return;
            }

            var clientId = Guid.NewGuid().ToString();
            var session = new ClientSession(clientId, connection)
            {
                Name = join.Name.Trim(),
                Email = (join.Email ?? string.Empty).Trim()
            };

            Console.WriteLine($"Подключён (защищённый канал): {session.Name} ({clientId})");

            var handler = new ClientHandler(session, _session);
            var task = handler.RunAsync(ct);
            lock (_handlers) _handlers.Add(task);

            await task;
        }
        catch (ProtocolException ex)
        {
            Console.WriteLine($"Ошибка протокола: {ex.Message}");
        }
        catch (OperationCanceledException)
        {
            // Штатно
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Ошибка клиента: {ex.Message}");
        }
        finally
        {
            if (connection is not null)
            {
                await connection.DisposeAsync();
            }
            tcpClient.Close();
        }
    }

    public void Stop() => _cts.Cancel();
}


