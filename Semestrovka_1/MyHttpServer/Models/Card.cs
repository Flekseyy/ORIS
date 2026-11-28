namespace MyHttpServer.Models;

/// <summary>
/// Карточка. Это и модель чтения (результат JOIN cards + factions + sets), и модель записи для админки.
/// SetName заполняется только при чтении, SetCode - и при чтении, и при записи (по нему ищется сет).
/// </summary>
public class Card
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

    /// <summary>Название сета на языке интерфейса (только для показа).</summary>
    public string SetName { get; set; } = string.Empty;

    /// <summary>Код сета из sets.code: им фильтруют список и выбирают сет в форме.</summary>
    public string SetCode { get; set; } = string.Empty;

    public string ImageUrl { get; set; } = string.Empty;
}

