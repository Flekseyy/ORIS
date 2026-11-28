namespace MyHttpServer.Models;

/// <summary>Допустимые значения справочных полей карточки (порядок как в панели фильтров на сайте)</summary>
public static class CardCatalog
{
    /// <summary>
    /// Последняя кнопка «7+»: значение 7 в фильтре означает «7 и больше», а не ровно 7.
    /// Если поставить здесь 12, то «7+» начнёт искать только карты со стоимостью ровно 7.
    /// </summary>
    public const int MaxKredits = 7;

    public static readonly IReadOnlyList<string> Nations =
        ["Germany", "Britain", "Soviet", "USA", "Japan", "France", "Italy", "Poland", "Finland", "Sweden", "Anzac"];

    public static readonly IReadOnlyList<string> Types =
        ["Infantry", "Artillery", "Tank", "Bomber", "Fighter", "Order", "Countermeasure"];

    public static readonly IReadOnlyList<string> Rarities =
        ["Standard", "Limited", "Special", "Elite"];

    /// <summary>Возвращает значение в каноническом написании или null, если его нет в списке.</summary>
    public static string? Canonical(IReadOnlyList<string> allowed, string? value)
        => allowed.FirstOrDefault(a => a.Equals(value?.Trim(), StringComparison.OrdinalIgnoreCase));
}