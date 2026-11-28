namespace MiniHttpServer.ORM.Interfaces;

/// <summary>Только запись. Отдельно от чтения, чтобы не обязывать реализовывать CRUD там, где он не нужен.</summary>
public interface IWriteRepository<T> where T : class
{
    Task<T> AddAsync(T entity, CancellationToken cancellationToken = default);
    Task<bool> UpdateAsync(int id, T entity, CancellationToken cancellationToken = default);
    Task<bool> DeleteAsync(int id, CancellationToken cancellationToken = default);
}   