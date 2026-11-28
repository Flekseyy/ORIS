using MiniHttpServer.ORM.Interfaces;
using MiniHttpServer.ORM.Setting;

namespace MiniHttpServer.ORM.Repositories;

/// <summary>
/// Репозиторий с записью для сущности, свойства которой совпадают с колонками одной таблицы.
/// Чтение наследует от ReadOnlyRepository, поэтому код чтения живёт в одном месте.
/// </summary>
public abstract class Repository<T>(IOrmContext orm, string tableName)
    : ReadOnlyRepository<T>(orm, tableName), IRepository<T> where T : class, new()
{
    public virtual async Task<T> AddAsync(T entity, CancellationToken cancellationToken = default)
    {
        await Orm.InsertAsync(TableName, entity, cancellationToken);
        return entity;
    }

    public virtual async Task<bool> UpdateAsync(int id, T entity, CancellationToken cancellationToken = default)
        => await Orm.UpdateAsync(TableName, id, entity, cancellationToken) > 0;

    public virtual async Task<bool> DeleteAsync(int id, CancellationToken cancellationToken = default)
        => await Orm.DeleteAsync(TableName, id, cancellationToken) > 0;
}