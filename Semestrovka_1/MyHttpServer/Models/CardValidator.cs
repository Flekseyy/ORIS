using MyHttpServer.Interfaces;

namespace MyHttpServer.Models;

public sealed class CardValidator : ICardValidator
{
    public string? Validate(Card? card)
    {
        if (card is null) return "Карточка не может быть null";
        if (string.IsNullOrWhiteSpace(card.Name)) return "Название обязательно";

        var nation = CardCatalog.Canonical(CardCatalog.Nations, card.Nation);
        if (nation is null)
            return $"Неизвестная нация. Допустимо: {string.Join(", ", CardCatalog.Nations)}";

        var type = CardCatalog.Canonical(CardCatalog.Types, card.Type);
        if (type is null)
            return $"Неизвестный тип. Допустимо: {string.Join(", ", CardCatalog.Types)}";

        var rarity = CardCatalog.Canonical(CardCatalog.Rarities, card.Rarity);
        if (rarity is null)
            return $"Неизвестная редкость. Допустимо: {string.Join(", ", CardCatalog.Rarities)}";

        if (card.Kredits < 0) return "Кредиты не могут быть отрицательными";
        if (card.OperationCost < 0) return "Стоимость операции не может быть отрицательной";
        if (card.Attack < 0 || card.Defense < 0)
            return "Атака и защита не могут быть отрицательными";
        if (card.Attack.HasValue != card.Defense.HasValue)
            return "Атаку и защиту нужно указывать вместе";
        
        card.Name = card.Name.Trim();
        card.Nation = nation;
        card.Type = type;
        card.Rarity = rarity;
        card.AbilityName = card.AbilityName?.Trim() ?? string.Empty;
        card.Text = card.Text?.Trim() ?? string.Empty;
        card.SetCode = card.SetCode?.Trim() ?? string.Empty;
        card.ImageUrl = card.ImageUrl?.Trim() ?? string.Empty;

        return null;
    }
}