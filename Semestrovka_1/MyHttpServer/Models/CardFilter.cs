namespace MyHttpServer.Models;

/// <summary>Нормализованные параметры поиска, используемые прикладным и инфраструктурным слоями.</summary>
public sealed class CardFilter
{
    public const int DefaultPageSize = 20;
    public const int MaxPageSize = 60;

    public string Search { get; init; } = string.Empty;
    public IReadOnlyList<string> Nations { get; init; } = [];
    public IReadOnlyList<string> Types { get; init; } = [];
    public IReadOnlyList<string> Rarities { get; init; } = [];
    public IReadOnlyList<int> Kredits { get; init; } = [];
    public string CardSet { get; init; } = string.Empty;
    public bool IncludeSpawnable { get; init; }
    public bool IncludeReserved { get; init; }
    public string Sort { get; init; } = string.Empty;
    public bool Descending { get; init; }
    public int Page { get; init; } = 1;
    public int PageSize { get; init; } = DefaultPageSize;
}

public sealed record FilterOption(string Value, string Label, bool Selected);
