using System.Security.Cryptography;

namespace RedDragonGame.Protocol;
/// <summary>
/// Управляет генерацией сеансового 32-байтного ключа AES-256 через ECDH
/// </summary>
public sealed class KeyExchangeSession : IDisposable
{
    private readonly ECDiffieHellman _ecdh = ECDiffieHellman.Create(ECCurve.NamedCurves.nistP256);
    private bool _disposed;

    /// <summary>
    /// Возвращает публичный ключ, который нужно отправить другой стороне.
    /// </summary>
    public byte[] GetPublicKey()
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        return _ecdh.ExportSubjectPublicKeyInfo();
    }

    /// <summary>
    /// Вычисляет общий 32-байтный ключ
    /// </summary>
    public byte[] DeriveSharedKey(byte[] remotePublicKey)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        ArgumentNullException.ThrowIfNull(remotePublicKey);

        try
        {
            using var remoteEcdh = ECDiffieHellman.Create();
            remoteEcdh.ImportSubjectPublicKeyInfo(remotePublicKey, out _);
            return _ecdh.DeriveKeyFromHash(remoteEcdh.PublicKey, HashAlgorithmName.SHA256);
        }
        catch (CryptographicException ex)
        {
            throw new ProtocolException("Некорректный публичный ключ удалённой стороны", ex);
        }
    }

    public void Dispose()
    {
        if (_disposed) return;
        _ecdh.Dispose();
        _disposed = true;
    }
}