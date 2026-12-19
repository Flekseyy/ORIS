using RedDragonGame.Core.Event_s;

namespace RedDragonGame.Core.Record_s;

public sealed record ReactionPassed(string PlayerId) : TavernEvent;