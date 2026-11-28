using MiniHttpServer.ORM.Interfaces;
using MiniHttpServer.ORM.Repositories;
using MyHttpServer.Interfaces;
using MyHttpServer.Models;

namespace MyHttpServer.Repositories;

public sealed class UserRepository(IOrmContext orm)
    : Repository<User>(orm, "users"), IUserRepository
{
    public async Task<User?> GetByLoginAsync(
        string login,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(login);

        const string sql = """
            SELECT
                id AS "Id",
                login AS "Login",
                password_hash AS "PasswordHash",
                created_at AS "CreatedAt",
                updated_at AS "UpdatedAt"
            FROM users
            WHERE login = @login
            LIMIT 1
            """;

        var users = await orm.QueryRawAsync<User>(
            sql,
            [new("@login", login.Trim())],
            cancellationToken);

        return users.FirstOrDefault();
    }

    public async Task UpdatePasswordHashAsync(
        int userId,
        string passwordHash,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(passwordHash);

        const string sql = """
            UPDATE users
            SET password_hash = @passwordHash,
                updated_at = CURRENT_TIMESTAMP
            WHERE id = @id
            """;

        await orm.ExecuteRawAsync(
            sql,
            [new("@passwordHash", passwordHash), new("@id", userId)],
            cancellationToken);
    }
}
