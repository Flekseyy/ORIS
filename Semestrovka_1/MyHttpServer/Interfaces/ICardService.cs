using MiniHttpServer.ORM.Setting;
using MyHttpServer.DTO_S;
using MyHttpServer.Models;
using MyHttpServer.Services;

namespace MyHttpServer.Interfaces;

/// <summary>Прикладные сценарии работы с карточками.</summary>
public interface ICardService
{
    Task<PagedResult<CardResponse>> SearchAsync(CardFilter filter, CancellationToken cancellationToken = default);
    Task<CardResponse?> GetByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<CardSummaryDto>> GetSummariesAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<string>> GetSetsAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<string>> GetSetCodesAsync(CancellationToken cancellationToken = default);
    Task<ServiceResult<CardResponse>> AddAsync(CreateCardRequest request, CancellationToken cancellationToken = default);
    Task<ServiceResult<CardResponse>> UpdateAsync(int id, UpdateCardRequest request, CancellationToken cancellationToken = default);
    Task<ServiceResult<bool>> DeleteAsync(int id, CancellationToken cancellationToken = default);
}
