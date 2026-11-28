namespace MyHttpServer.DTO_S;

/// <summary>Облегчённые данные карточки для таблицы административной панели.</summary>
public sealed class CardSummaryDto
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Nation { get; set; } = string.Empty;
    public string SetName { get; set; } = string.Empty;
}
