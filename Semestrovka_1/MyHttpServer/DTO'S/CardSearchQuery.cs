namespace MyHttpServer.DTO_S;

/// <summary>Параметры поиска, поступающие из query string.</summary>
public sealed class CardSearchQuery
{
    public string? Search { get; set; }
    public string? Nations { get; set; }
    public string? Types { get; set; }
    public string? Rarities { get; set; }
    public string? Kredits { get; set; }
    public string? Set { get; set; }
    public bool IncludeSpawnable { get; set; }
    public bool IncludeReserved { get; set; }
    public string? Sort { get; set; }
    public bool Desc { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = MyHttpServer.Models.CardFilter.DefaultPageSize;
}
