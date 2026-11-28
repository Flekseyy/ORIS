using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using MyHttpServer.Interfaces;

namespace MyHttpServer.Services;

/// <summary>
/// Хранит новые пароли в формате PBKDF2-SHA256.
/// Для совместимости поддерживает проверку прежних SHA-256-хешей;
/// после успешного входа такие хеши можно безопасно заменить новыми.
/// </summary>
public sealed class PasswordHasher : IPasswordHasher
{
    private const string Algorithm = "pbkdf2-sha256";
    private const int Iterations = 600_000;
    private const int SaltSize = 16;
    private const int HashSize = 32;
    private const int MaxAcceptedIterations = 2_000_000;

    public string Hash(string password)
    {
        ArgumentNullException.ThrowIfNull(password);

        var salt = RandomNumberGenerator.GetBytes(SaltSize);
        var hash = Rfc2898DeriveBytes.Pbkdf2(
            password,
            salt,
            Iterations,
            HashAlgorithmName.SHA256,
            HashSize);

        return string.Join(
            "$",
            Algorithm,
            Iterations.ToString(CultureInfo.InvariantCulture),
            Convert.ToBase64String(salt),
            Convert.ToBase64String(hash));
    }

    public bool Verify(string password, string storedHash)
    {
        ArgumentNullException.ThrowIfNull(password);
        if (string.IsNullOrWhiteSpace(storedHash))
            return false;

        if (!TryParsePbkdf2Hash(storedHash, out var iterations, out var salt, out var expectedHash))
            return VerifyLegacySha256(password, storedHash);
        var actualHash = Rfc2898DeriveBytes.Pbkdf2(
            password,
            salt,
            iterations,
            HashAlgorithmName.SHA256,
            expectedHash.Length);

        return CryptographicOperations.FixedTimeEquals(actualHash, expectedHash);

    }

    public bool NeedsRehash(string storedHash)
    {
        if (TryParsePbkdf2Hash(storedHash, out var iterations, out _, out _))
            return iterations < Iterations;
        
        return IsLegacySha256Hash(storedHash);
    }

    private static bool VerifyLegacySha256(string password, string storedHash)
    {
        if (!IsLegacySha256Hash(storedHash))
            return false;

        try
        {
            var expectedHash = Convert.FromHexString(storedHash);
            var actualHash = SHA256.HashData(Encoding.UTF8.GetBytes(password));
            return CryptographicOperations.FixedTimeEquals(actualHash, expectedHash);
        }
        catch (FormatException)
        {
            return false;
        }
    }

    private static bool IsLegacySha256Hash(string? value)
    {
        if (value is null || value.Length != 64)
            return false;

        return value.All(Uri.IsHexDigit);
    }

    private static bool TryParsePbkdf2Hash(
        string? storedHash,
        out int iterations,
        out byte[] salt,
        out byte[] expectedHash)
    {
        iterations = 0;
        salt = [];
        expectedHash = [];

        if (string.IsNullOrWhiteSpace(storedHash))
            return false;

        var parts = storedHash.Split('$');
        if (parts.Length != 4 || !parts[0].Equals(Algorithm, StringComparison.Ordinal))
            return false;

        if (!int.TryParse(parts[1], NumberStyles.None, CultureInfo.InvariantCulture, out iterations) ||
            iterations < 100_000 || iterations > MaxAcceptedIterations)
        {
            return false;
        }

        try
        {
            salt = Convert.FromBase64String(parts[2]);
            expectedHash = Convert.FromBase64String(parts[3]);
        }
        catch (FormatException)
        {
            return false;
        }

        return salt.Length is >= 8 and <= 64 && expectedHash.Length is >= 16 and <= 64;
    }
}
