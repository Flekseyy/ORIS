using MyHttpServer.Framework.Handlers;

namespace MyHttpServer.DTO_S;

/// <summary>
/// Общие поля входных запросов на создание и изменение карточки.
/// Id и SetName намеренно отсутствуют: их нельзя задавать из клиентского запроса.
/// </summary>
public abstract class CardWriteRequest
{
    public string? Name { get; set; }
    public string? Nation { get; set; }
    public string? Rarity { get; set; }
    public string? Type { get; set; }
    public int Kredits { get; set; }
    public int? OperationCost { get; set; }
    public int? Attack { get; set; }
    public int? Defense { get; set; }
    public string? AbilityName { get; set; }
    public string? Text { get; set; }
    public string? SetCode { get; set; }
    public string? ImageUrl { get; set; }
    
    public UploadedFile? Image { get; set; }
}
