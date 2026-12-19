using System.Buffers.Binary;
using System.Net.Sockets;
using System.Security.Cryptography;
using RedDragonGame.Protocol.Messages;
using RedDragonGame.Protocol.Serializate;

namespace RedDragonGame.Protocol;

/// <summary>
/// Сетевое соединение для обмена пакетами
/// </summary>
public sealed class PacketConnection : IAsyncDisposable, IDisposable
{
    private const int HeaderSize = 5;
    private const int MaxPayloadSize = 16 * 1024 * 1024;

    private readonly Stream _stream;
    private byte[]? _key;
    private readonly SemaphoreSlim _sendLock = new(1, 1);
    private readonly bool _leaveOpen;

    private bool _disposed;

    /// <summary>
    /// Создаёт соединение поверх существующего потока.
    /// </summary>
    /// <param name="stream">TCP-поток</param>
    /// <param name="key">
    /// 32-байтовый AES-256 ключ. Если null — шифрование отключено.
    /// </param>
    /// <param name="leaveOpen">Не закрывать поток при Dispose.</param>
    private PacketConnection(Stream stream, byte[]? key = null, bool leaveOpen = false)
    {
        ArgumentNullException.ThrowIfNull(stream);
        if (key is not null && key.Length != 32)
        {
            throw new ArgumentException(
                $"Для AES-256 требуется ключ длиной 32 байта. Получено: {key.Length}",
                nameof(key));
        }

        if (!stream.CanRead || !stream.CanWrite)
        {
            throw new ArgumentException(
                "Поток должен поддерживать чтение и запись", nameof(stream));
        }

        _stream = stream;
        _key = (byte[])key?.Clone()!;
        _leaveOpen = leaveOpen;
    }

    /// <summary>
    /// Создаёт соединение поверх TcpClient
    /// </summary>
    private PacketConnection(TcpClient client, byte[]? key = null)
        : this(
              (client ?? throw new ArgumentNullException(nameof(client))).GetStream(),
              key,
              leaveOpen: false)
    {
    }

    /// <summary>
    /// Отправляет сообщение. Потокобезопасно
    /// </summary>
    public async Task SendAsync<T>(T message, CancellationToken ct = default)
        where T : class
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        ArgumentNullException.ThrowIfNull(message);

        var packetType = PacketTypeManager.GetPacketType(typeof(T));
        var packet = PacketConverter.Serialize(packetType, message);
        var payload = packet.ToBytes();
        
        var frameBody = _key is null
            ? payload
            : ProtocolEncryptor.Encrypt(payload, _key);

        if (frameBody.Length > MaxPayloadSize)
        {
            throw new ProtocolException(
                $"Размер кадра ({frameBody.Length}) превышает допустимый лимит {MaxPayloadSize}");
        }
        
        var header = new byte[HeaderSize];
        header[0] = (byte)packetType;
        BinaryPrimitives.WriteInt32LittleEndian(header.AsSpan(1), frameBody.Length);

        await _sendLock.WaitAsync(ct).ConfigureAwait(false);
        try
        {
            await _stream.WriteAsync(header, ct).ConfigureAwait(false);
            await _stream.WriteAsync(frameBody, ct).ConfigureAwait(false);
            await _stream.FlushAsync(ct).ConfigureAwait(false);
        }
        catch (Exception ex) when (ex is IOException or ObjectDisposedException or OperationCanceledException)
        {
            throw new ProtocolException("Ошибка отправки пакета", ex);
        }
        finally
        {
            _sendLock.Release();
        }
    }

    /// <summary>
    /// Читает одно сообщение. Блокируется до получения полного пакета
    /// </summary>
    public async Task<T?> ReceiveAsync<T>(CancellationToken ct = default)
        where T : class
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        
        var header = new byte[HeaderSize];
        var read = await ReadExactAsync(header, 0, HeaderSize, ct).ConfigureAwait(false);
        if (read == 0) return null;

        var packetTypeByte = header[0];
        var length = BinaryPrimitives.ReadInt32LittleEndian(header.AsSpan(1));

        if (length < 0 || length > MaxPayloadSize)
        {
            throw new ProtocolException(
                $"Недопустимый размер кадра: {length}");
        }
        var expectedType = typeof(T);
        var expectedPacketType = PacketTypeManager.GetPacketType(expectedType);
        if ((byte)expectedPacketType != packetTypeByte)
        {
            throw new ProtocolException(
                $"Ожидался пакет типа {(byte)expectedPacketType} ({expectedType.Name}), " +
                $"но получен {(int)packetTypeByte}");
        }

        var frameBody = new byte[length];
        if (length > 0)
        {
            var bodyRead = await ReadExactAsync(frameBody, 0, length, ct).ConfigureAwait(false);
            if (bodyRead == 0)
            {
                throw new ProtocolException(
                    "Соединение закрыто в середине кадра");
            }
        }

        var payload = _key is null
            ? frameBody
            : ProtocolEncryptor.Decrypt(frameBody, _key);

        try
        {
            var packet = Packet.FromBytes((PacketType)packetTypeByte, payload);
            return PacketConverter.Deserialize<T>(packet);
        }
        catch (Exception ex) when (ex is InvalidDataException or InvalidOperationException)
        {
            throw new ProtocolException("Ошибка десериализации пакета", ex);
        }
    }

    /// <summary>
    /// Читает сообщение любого типа. Возвращает тип и само сообщение
    /// </summary>
    public async Task<(PacketType Type, object Message)?> ReceiveAnyAsync(
        CancellationToken ct = default)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);

        var header = new byte[HeaderSize];
        var read = await ReadExactAsync(header, 0, HeaderSize, ct).ConfigureAwait(false);
        if (read == 0) return null;

        var packetTypeByte = header[0];
        var length = BinaryPrimitives.ReadInt32LittleEndian(header.AsSpan(1));

        if (length < 0 || length > MaxPayloadSize)
        {
            throw new ProtocolException($"Недопустимый размер кадра: {length}");
        }

        var frameBody = new byte[length];
        if (length > 0)
        {
            var bodyRead = await ReadExactAsync(frameBody, 0, length, ct).ConfigureAwait(false);
            if (bodyRead == 0)
            {
                throw new ProtocolException("Соединение закрыто в середине кадра");
            }
        }

        var payload = _key is null
            ? frameBody
            : ProtocolEncryptor.Decrypt(frameBody, _key);

        PacketType packetType;
        try
        {
            packetType = (PacketType)packetTypeByte;
        }
        catch
        {
            throw new ProtocolException($"Неизвестный тип пакета: {packetTypeByte}");
        }

        var messageType = PacketTypeManager.GetMessageType(packetType);
        var packet = Packet.FromBytes(packetType, payload);
        
        var method = typeof(PacketConverter)
            .GetMethod(nameof(PacketConverter.Deserialize))!
            .MakeGenericMethod(messageType);

        var message = method.Invoke(null, [packet, false])!;
        return (packetType, message);
    }

    /// <summary>
    /// Читает ровно <paramref name="count"/> байт. Возвращает 0 только при EOF в самом начале
    /// </summary>
    private async Task<int> ReadExactAsync(
        byte[] buffer, int offset, int count, CancellationToken ct)
    {
        var totalRead = 0;
        while (totalRead < count)
        {
            int read;
            try
            {
                read = await _stream.ReadAsync(
                    buffer.AsMemory(offset + totalRead, count - totalRead), ct)
                    .ConfigureAwait(false);
            }
            catch (Exception ex) when (ex is IOException or ObjectDisposedException)
            {
                throw new ProtocolException("Ошибка чтения из потока", ex);
            }

            if (read == 0)
            {
                if (totalRead == 0) return 0;
                throw new ProtocolException(
                    $"Соединение закрыто в середине данных" +
                    $"Ожидалось {count} байт, получено {totalRead}");
            }

            totalRead += read;
        }
        return totalRead;
    }
    /// <summary>
    /// Серверное рукопожатие: принимает публичный ключ клиента, отправляет свой и включает шифрование
    /// </summary>
    public static async Task<PacketConnection> AcceptWithEcdhAsync(TcpClient tcpClient, CancellationToken ct = default)
    {
        var connection = new PacketConnection(tcpClient, key: null);

        using var ecdh = new KeyExchangeSession();

       
        var clientHandshake = await connection.ReceiveAsync<KeyExchangeMessage>(ct)
                              ?? throw new ProtocolException("Клиент разорвал соединение во время обмена ключами");

        await connection.SendAsync(new KeyExchangeMessage 
        { 
            PublicKey = Convert.ToBase64String(ecdh.GetPublicKey()) 
        }, ct);

        connection._key = ecdh.DeriveSharedKey(Convert.FromBase64String(clientHandshake.PublicKey));


        return connection;
    }

    /// <summary>
    /// Клиентское рукопожатие: отправляет свой публичный ключ, получает ключ сервера и включает шифрование
    /// </summary>
    public static async Task<PacketConnection> ConnectWithEcdhAsync(TcpClient tcpClient, CancellationToken ct = default)
    {
        var connection = new PacketConnection(tcpClient, key: null);

        using var ecdh = new KeyExchangeSession();

        await connection.SendAsync(new KeyExchangeMessage 
        { 
            PublicKey = Convert.ToBase64String(ecdh.GetPublicKey()) 
        }, ct);

        var serverHandshake = await connection.ReceiveAsync<KeyExchangeMessage>(ct)
                              ?? throw new ProtocolException("Сервер разорвал соединение во время обмена ключами");

        connection._key = ecdh.DeriveSharedKey(Convert.FromBase64String(serverHandshake.PublicKey));

        return connection;
    }
    public void  Dispose()
    {
        if (_disposed) return;
        _disposed = true;

        _sendLock.Dispose();
        if (!_leaveOpen) _stream.Dispose();
        if (_key is not null)
        {
            CryptographicOperations.ZeroMemory(_key);
            _key = null;
        }
    }

    public ValueTask DisposeAsync()
    {
        Dispose();
        return ValueTask.CompletedTask;
    }
}
