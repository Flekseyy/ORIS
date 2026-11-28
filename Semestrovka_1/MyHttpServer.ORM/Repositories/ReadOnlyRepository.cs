using MiniHttpServer.ORM.Interfaces;
using MiniHttpServer.ORM.Query;
using MiniHttpServer.ORM.Setting;

namespace MiniHttpServer.ORM.Repositories;

/// <summary>
/// Базовый репозиторий только для чтения. Для моделей, которые собираются JOIN-запросом и в таблицу не пишутся.
/// Все методы virtual: наследник заменяет их своим SQL.
/// </summary>
public abstract class ReadOnlyRepository<T> : IReadOnlyRepository<T> where T : class, new()
{
    protected ReadOnlyRepository(IOrmContext orm, string tableName)
    {
        ArgumentNullException.ThrowIfNull(orm);
        SqlIdentifier.Quote(tableName);
        Orm = orm;
        TableName = tableName;
    }

    protected IOrmContext Orm { get; }
    protected string TableName { get; }

    public virtual Task<IReadOnlyList<T>> GetAllAsync(CancellationToken cancellationToken = default)
        => Orm.GetAllAsync<T>(TableName, cancellationToken);

    public virtual Task<T?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
        => Orm.GetByIdAsync<T>(TableName, id, cancellationToken);

    public virtual Task<IReadOnlyList<T>> FindAsync(QueryOptions options, CancellationToken cancellationToken = default)
        => Orm.QueryAsync<T>(TableName, options, cancellationToken);

    public virtual Task<int> CountAsync(QueryOptions? options = null, CancellationToken cancellationToken = default)
        => Orm.CountAsync<T>(TableName, options ?? new QueryOptions(), cancellationToken);
    
}
