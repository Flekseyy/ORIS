using MiniHttpServer.ORM.Query;
using Npgsql;

namespace MiniHttpServer.ORM.Interfaces;

public interface IOrmContext
{
    Task<IReadOnlyList<T>> GetAllAsync<T>(string tableName, CancellationToken cancellationToken = default)
        where T : class, new();

    Task<T?> GetByIdAsync<T>(string tableName, int id, CancellationToken cancellationToken = default)
        where T : class, new();

    Task<IReadOnlyList<T>> QueryAsync<T>(string tableName, QueryOptions options, CancellationToken cancellationToken = default)
        where T : class, new();

    Task<int> CountAsync<T>(string tableName, QueryOptions options, CancellationToken cancellationToken = default)
        where T : class, new();

    Task<IReadOnlyList<string>> GetDistinctAsync(string tableName, string column, CancellationToken cancellationToken = default);

    Task<int> InsertAsync<T>(string tableName, T entity, CancellationToken cancellationToken = default)
        where T : class;

    Task<int> UpdateAsync<T>(string tableName, int id, T entity, CancellationToken cancellationToken = default)
        where T : class;

    Task<int> DeleteAsync(string tableName, int id, CancellationToken cancellationToken = default);
    
    Task<T> ExecuteInTransactionAsync<T>(
        Func<NpgsqlConnection, NpgsqlTransaction, CancellationToken, Task<T>> action,
        CancellationToken cancellationToken = default);
    
    /// <summary>
    /// Выполняет произвольный SELECT и мапит строки в T. Колонки сопоставляются со свойствами T без учёта регистра.
    /// Параметры передаются как @name в SQL и в списке parameters
    /// </summary>
    Task<IReadOnlyList<T>> QueryRawAsync<T>(
        string sql,
        IReadOnlyList<KeyValuePair<string, object?>>? parameters = null,
        CancellationToken cancellationToken = default)
        where T : class, new();

    /// <summary>
    /// Выполняет произвольную команду (INSERT / UPDATE / DELETE / DDL) и возвращает число затронутых строк.
    /// Нужна репозиториям со сложной записью, чтобы им не приходилось самим открывать NpgsqlConnection
    /// </summary>
    Task<int> ExecuteRawAsync(
        string sql,
        IReadOnlyList<KeyValuePair<string, object?>>? parameters = null,
        CancellationToken cancellationToken = default);
}
