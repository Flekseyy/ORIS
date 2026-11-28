namespace MyHttpServer.DTO_S;

/// <summary>Данные карточки, которые разрешено возвращать клиенту и шаблонам.</summary>
public sealed class CardResponse
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Nation { get; set; } = string.Empty;
    public string Rarity { get; set; } = string.Empty;
    public string Type { get; set; } = string.Empty;
    public int Kredits { get; set; }
    public int? OperationCost { get; set; }
    public int? Attack { get; set; }
    public int? Defense { get; set; }
    public string AbilityName { get; set; } = string.Empty;
    public string Text { get; set; } = string.Empty;
    public string SetName { get; set; } = string.Empty;
    public string SetCode { get; set; } = string.Empty;
    public string ImageUrl { get; set; } = string.Empty;
}
