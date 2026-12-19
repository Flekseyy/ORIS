using System.Security.Cryptography;

namespace RedDragonGame.Protocol;

/// <summary>
/// Шифрование/дешифрование пакетов с использованием AES-256-GCM.
/// Формат зашифрованного payload: [Nonce (12)] [Tag (16)] [Ciphertext (N)].
/// </summary>
public static class ProtocolEncryptor
{
    private const int NonceSize = 12;
    private const int TagSize = 16;
    private const int KeySize = 32;

    /// <summary>
    /// Шифрует данные с использованием AES-256-GCM.
    /// </summary>
    /// <param name="plaintext">Открытые данные</param>
    /// <param name="key">32-байтовый AES-ключ</param>
    /// <param name="associatedData">
    /// Опциональные связанные данные (AAD). Не шифруются,
    /// но подписываются. Например, PacketType для привязки к типу пакета.
    /// </param>
    public static byte[] Encrypt(
        byte[] plaintext,
        byte[] key,
        byte[]? associatedData = null)
    {
        ValidateKey(key);
        ArgumentNullException.ThrowIfNull(plaintext);

        var nonce = RandomNumberGenerator.GetBytes(NonceSize);
        var ciphertext = new byte[plaintext.Length];
        var tag = new byte[TagSize];

        using var aesGcm = new AesGcm(key, TagSize);
        aesGcm.Encrypt(nonce, plaintext, ciphertext, tag, associatedData);
        
        var result = new byte[NonceSize + TagSize + ciphertext.Length];
        Buffer.BlockCopy(nonce, 0, result, 0, NonceSize);
        Buffer.BlockCopy(tag, 0, result, NonceSize, TagSize);
        Buffer.BlockCopy(ciphertext, 0, result, NonceSize + TagSize, ciphertext.Length);
        return result;
    }

    /// <summary>
    /// Дешифрует данные. При повреждении или подмене данных выбрасывает CryptographicException
    /// </summary>
    public static byte[] Decrypt(byte[] payload, byte[] key, byte[]? associatedData = null)
    {
        ValidateKey(key);
        ArgumentNullException.ThrowIfNull(payload);

        var cipherLength = payload.Length - NonceSize - TagSize;
        if (cipherLength < 0)
        {
            throw new ProtocolException(
                "Зашифрованный payload слишком мал: отсутствует nonce или tag.");
        }

        var payloadSpan = payload.AsSpan();
        var nonce = payloadSpan.Slice(0, NonceSize);
        var tag = payloadSpan.Slice(NonceSize, TagSize);
        var ciphertext = payloadSpan.Slice(NonceSize + TagSize, cipherLength);
        var plaintext = new byte[cipherLength];

        using var aesGcm = new AesGcm(key, TagSize);
        try
        {
            aesGcm.Decrypt(nonce, ciphertext, tag, plaintext, associatedData);
        }
        catch (CryptographicException ex)
        {
            throw new ProtocolException(
                "Ошибка аутентификации: данные повреждены или ключ неверный", ex);
        }

        return plaintext;
    }

    /// <summary>
    /// Проверяет валидность ключа.
    /// </summary>
    private static void ValidateKey(byte[] key)
    {
        ArgumentNullException.ThrowIfNull(key);

        if (key.Length != KeySize)
        {
            throw new ArgumentException(
                $"Для AES-256 требуется ключ длиной {KeySize} байт. Получено: {key.Length}",
                nameof(key));
        }
    }
}