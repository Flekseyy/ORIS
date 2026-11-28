using MiniHttpServer.ORM.Interfaces;
using MyHttpServer.Framework.Handlers;
using MyHttpServer.Models;

namespace MyHttpServer.Interfaces;

/// <summary>
/// Запись карточек. Нужен только админке.
/// </summary>
public interface ICardWriteRepository : IWriteRepository<Card>
{
    Task SaveImageAsync(
        long cardId,
        UploadedFile image,
        CancellationToken cancellationToken = default);
}