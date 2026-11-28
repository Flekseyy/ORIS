using MiniHttpServer.ORM.Interfaces;
using MiniHttpServer.ORM.Setting;
using MyHttpServer.DTO_S;
using MyHttpServer.Models;

namespace MyHttpServer.Interfaces;

/// <summary>Контракт чтения карточек и справочных данных.</summary>
public interface ICardReadRepository : IReadOnlyRepository<Card>
{
    Task<PagedResult<Card>> SearchAsync(CardFilter filter, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<CardSummaryDto>> GetSummariesAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<string>> GetSetsAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<string>> GetSetCodesAsync(CancellationToken cancellationToken = default);
}
