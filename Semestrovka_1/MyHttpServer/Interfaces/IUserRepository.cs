using MiniHttpServer.ORM.Interfaces;
using MyHttpServer.Models;

namespace MyHttpServer.Interfaces;

public interface IUserRepository : IRepository<User>
{
    Task<User?> GetByLoginAsync(string login, CancellationToken cancellationToken = default);

    Task UpdatePasswordHashAsync(
        int userId,
        string passwordHash,
        CancellationToken cancellationToken = default);
}
