using MiniHttpServer.ORM.Repositories;

namespace MiniHttpServer.ORM.Interfaces;
/// <summary>
/// Полный репозиторий: чтение + запись. Наследует оба интерфейса.
/// Для обратной совместимости оставлен как есть - существующий код не ломается.
/// </summary>
public interface IRepository<T> : IReadOnlyRepository<T>, IWriteRepository<T> where T : class, new()
{
}