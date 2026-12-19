
using RedDragonGame.Protocol;
using RedDragonGame.Protocol.Messages;

namespace RedDragonGame.Server;

/// <summary>
/// Обрабатывает входящие пакеты от одного клиента в цикле
/// </summary>
public sealed class ClientHandler(ClientSession session, GameSession gameSession)
{
    /// <summary>
    /// Основной цикл обработки клиента. Завершается при отключении или ошибке
    /// </summary>
    public async Task RunAsync(CancellationToken ct)
    {
        try
        {
            if (!await gameSession.JoinAsync(session)) return;

            while (!ct.IsCancellationRequested)
            {
                var received = await session.Connection.ReceiveAnyAsync(ct);
                if (received is null)
                {
                    break;
                }

                var (type, message) = received.Value;
                await DispatchAsync(type, message);
            }
        }
        catch (ProtocolException)
        {
            // Ошибка протокола - отключаем клиента
        }
        catch (OperationCanceledException)
        {
            // Штатная отмена
        }
        catch (Exception)
        {
            // Любая другая ошибка - отключаем
        }
        finally
        {
            await gameSession.LeaveAsync(session);
            await session.Connection.DisposeAsync();
        }
    }

    private async Task DispatchAsync(PacketType type, object message)
    {
        switch (type)
        {
            case PacketType.Ready:
                await gameSession.HandleReadyAsync(session, (ReadyMessage)message);
                break;
            case PacketType.ChooseCharacter:
                await gameSession.HandleChooseCharacterAsync(session, (ChooseCharacterMessage)message);
                break;
            case PacketType.Discard:
            case PacketType.PlayCard:
            case PacketType.Respond:
            case PacketType.OrderDrink:
            case PacketType.Skip:
            case PacketType.Drink:
                await gameSession.HandleGameMessageAsync(session, type, message);
                break;
            
            case PacketType.Welcome:
            case PacketType.Lobby:
            case PacketType.GameStarted:
            case PacketType.Hand:
            case PacketType.Snapshot:
            case PacketType.Events:
            case PacketType.Error:
            case PacketType.GameOver:
            case PacketType.Characters:
            case PacketType.Prompt:
                await session.Connection.SendAsync(new ErrorMessage
                {
                    Code = 3,
                    Text = $"Сообщение типа {type} не может быть отправлено клиентом."
                });
                break;

            case PacketType.Join:
                break;

            default:
                await session.Connection.SendAsync(new ErrorMessage
                {
                    Code = 4,
                    Text = $"Неподдерживаемый тип пакета: {type}."
                });
                break;
        }
    }
}


