namespace MyHttpServer.Interfaces;

/// <summary>Хеширует пароли, проверяет сохранённые хеши и определяет необходимость обновления формата.</summary>
public interface IPasswordHasher
{
    string Hash(string password);

    bool Verify(string password, string storedHash);

    bool NeedsRehash(string storedHash);
}
