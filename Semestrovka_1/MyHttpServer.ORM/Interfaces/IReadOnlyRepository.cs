using MiniHttpServer.ORM.Query;

namespace MiniHttpServer.ORM.Interfaces;

/// <summary>Только чтение. Нужен тем, чью модель нельзя записать в таблицу обычным ORM (JOIN, jsonb, внешние ключи).</summary>
public interface IReadOnlyRepository<T> where T : class, new()
{
    Task<IReadOnlyList<T>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<T?> GetByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<T>> FindAsync(QueryOptions options, CancellationToken cancellationToken = default);
    Task<int> CountAsync(QueryOptions? options = null, CancellationToken cancellationToken = default);
}