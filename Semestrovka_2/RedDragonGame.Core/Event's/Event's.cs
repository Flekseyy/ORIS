using RedDragonGame.Core.Enum_s;

namespace RedDragonGame.Core.Event_s
{
    public sealed record TurnStarted(string PlayerId) : TavernEvent;
    public sealed record CardsDiscarded(string PlayerId, int Count) : TavernEvent;
    public sealed record CardsDrawn(string PlayerId, int Count) : TavernEvent;
    public sealed record DeckReshuffled(string PlayerId) : TavernEvent;
    public sealed record DrinkOrdered(string OrdererId, string TargetId) : TavernEvent;
    public sealed record DrinkDeckReshuffled(int PaidPerPlayer) : TavernEvent;
    public sealed record DrinkRevealed(string PlayerId, string DrinkId, string Title, int Alcohol, int FortitudeDelta) : TavernEvent;
    public sealed record Sobered(string PlayerId, int Amount) : TavernEvent;
    /// <summary>Изменение показателей игрока</summary>
    public sealed record StatsChanged(string PlayerId, int Fortitude, int Alcohol, int Gold) : TavernEvent;
    public sealed record ContestResult(string? WinnerId) : TavernEvent;
    public sealed record PlayerEliminated(string PlayerId, EliminationReason Reason) : TavernEvent;
    public sealed record TavernGoldChanged(int Total) : TavernEvent;
    /// <summary>Партия окончена. Несколько WinnerIds - ничья между последними проигравшими.</summary>
    public sealed record GameFinished(IReadOnlyList<string> WinnerIds) : TavernEvent;

    public sealed record TavernResult(bool Success, string? Error, IReadOnlyList<TavernEvent> Events)
    {
        public static TavernResult Fail(string e) => new(false, e, []);
        public static TavernResult Ok(List<TavernEvent> ev) => new(true, null, ev);
    }
}
