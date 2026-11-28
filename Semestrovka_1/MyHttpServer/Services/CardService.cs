using MiniHttpServer.ORM.Setting;
using MyHttpServer.DTO_S;
using MyHttpServer.Interfaces;
using MyHttpServer.Mapping;
using MyHttpServer.Models;

namespace MyHttpServer.Services;

/// <summary>Реализует бизнес-сценарии карточек и координирует репозитории.</summary>
public sealed class CardService(
    ICardReadRepository readRepository,
    ICardWriteRepository writeRepository,
    ICardValidator validator,
    IImageValidator imageValidator) : ICardService
{
    public async Task<PagedResult<CardResponse>> SearchAsync(
        CardFilter filter,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(filter);

        var result = await readRepository.SearchAsync(filter, cancellationToken);
        var items = result.Items.Select(CardMapper.ToResponse).ToArray();
        return new PagedResult<CardResponse>(items, result.Total, result.Page, result.PageSize);
    }

    public async Task<CardResponse?> GetByIdAsync(
        int id,
        CancellationToken cancellationToken = default)
    {
        var card = await readRepository.GetByIdAsync(id, cancellationToken);
        return card is null ? null : CardMapper.ToResponse(card);
    }

    public Task<IReadOnlyList<CardSummaryDto>> GetSummariesAsync(
        CancellationToken cancellationToken = default)
        => readRepository.GetSummariesAsync(cancellationToken);

    public Task<IReadOnlyList<string>> GetSetsAsync(
        CancellationToken cancellationToken = default)
        => readRepository.GetSetsAsync(cancellationToken);

    public Task<IReadOnlyList<string>> GetSetCodesAsync(
        CancellationToken cancellationToken = default)
        => readRepository.GetSetCodesAsync(cancellationToken);

    public async Task<ServiceResult<CardResponse>> AddAsync(
        CreateCardRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var card = CardMapper.ToModel(request);
        var validationError = validator.Validate(card);
        if (validationError is not null)
            return ServiceResult<CardResponse>.ValidationFailure(validationError);
        
        var imageError = imageValidator.Validate(request.Image);
        if (imageError is not null)
            return ServiceResult<CardResponse>.ValidationFailure(imageError);

        card.Id = 0;

        try
        {
            var created = await writeRepository.AddAsync(card, cancellationToken);

            if (request.Image is not null)
            {
                try
                {
                    await writeRepository.SaveImageAsync(created.Id, request.Image, cancellationToken);
                }
                catch
                {
                    await writeRepository.DeleteAsync(created.Id, CancellationToken.None);
                    throw;
                }
            }

            return ServiceResult<CardResponse>.Success(CardMapper.ToResponse(created));
        }
        catch (ArgumentException exception)
        {
            return ServiceResult<CardResponse>.ValidationFailure(exception.Message);
        }
    }

    public async Task<ServiceResult<CardResponse>> UpdateAsync(
        int id,
        UpdateCardRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (id <= 0)
            return ServiceResult<CardResponse>.ValidationFailure("Идентификатор карточки должен быть положительным.");

        var card = CardMapper.ToModel(request);
        var validationError = validator.Validate(card);
        if (validationError is not null)
            return ServiceResult<CardResponse>.ValidationFailure(validationError);
        
        var imageError = imageValidator.Validate(request.Image);
        if (imageError is not null)
            return ServiceResult<CardResponse>.ValidationFailure(imageError);

        card.Id = id;

        try
        {
            var updated = await writeRepository.UpdateAsync(id, card, cancellationToken);

            if (!updated)
                return ServiceResult<CardResponse>.NotFound();

            if (request.Image is not null)
            {
                await writeRepository.SaveImageAsync(
                    id,
                    request.Image,
                    cancellationToken);
            }

            return ServiceResult<CardResponse>.Success(CardMapper.ToResponse(card));
        }
        catch (ArgumentException exception)
        {
            return ServiceResult<CardResponse>.ValidationFailure(exception.Message);
        }
    }

    public async Task<ServiceResult<bool>> DeleteAsync(
        int id,
        CancellationToken cancellationToken = default)
    {
        if (id <= 0)
            return ServiceResult<bool>.ValidationFailure("Идентификатор карточки должен быть положительным.");

        var deleted = await writeRepository.DeleteAsync(id, cancellationToken);
        return deleted
            ? ServiceResult<bool>.Success(true)
            : ServiceResult<bool>.NotFound();
    }
}
