using MyHttpServer.DTO_S;
using MyHttpServer.Models;
using MyHttpServer.Services;

namespace MyHttpServer.Mapping;

/// <summary>Преобразования между внутренней моделью Card и HTTP DTO.</summary>
public static class CardMapper
{
    public static Card ToModel(CardWriteRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);

        return new Card
        {
            Name = request.Name ?? string.Empty,
            Nation = request.Nation ?? string.Empty,
            Rarity = request.Rarity ?? string.Empty,
            Type = request.Type ?? string.Empty,
            Kredits = request.Kredits,
            OperationCost = request.OperationCost,
            Attack = request.Attack,
            Defense = request.Defense,
            AbilityName = request.AbilityName ?? string.Empty,
            Text = request.Text ?? string.Empty,
            SetCode = request.SetCode ?? string.Empty,
            ImageUrl = request.ImageUrl ?? string.Empty
        };
    }

    public static CardResponse ToResponse(Card card)
    {
        ArgumentNullException.ThrowIfNull(card);

        return new CardResponse
        {
            Id = card.Id,
            Name = card.Name,
            Nation = card.Nation,
            Rarity = card.Rarity,
            Type = card.Type,
            Kredits = card.Kredits,
            OperationCost = card.OperationCost,
            Attack = card.Attack,
            Defense = card.Defense,
            AbilityName = card.AbilityName,
            Text = card.Text,
            SetName = card.SetName,
            SetCode = card.SetCode,
            ImageUrl = ImageFormat.ToDataUrl(card.ImageUrl)
        };
    }

    /// <summary>Используется для повторного отображения введённых данных при ошибке валидации.</summary>
    public static CardResponse ToResponse(CardWriteRequest request)
        => ToResponse(ToModel(request));
}
