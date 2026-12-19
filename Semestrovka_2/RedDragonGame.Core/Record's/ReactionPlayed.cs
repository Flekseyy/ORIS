using RedDragonGame.Core.Event_s;

namespace RedDragonGame.Core.Record_s;

public sealed record ReactionPlayed(string PlayerId, int CardUid, string CardId, string Title, string? TargetId) : TavernEvent;