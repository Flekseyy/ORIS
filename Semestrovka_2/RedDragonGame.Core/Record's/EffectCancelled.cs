using RedDragonGame.Core.Event_s;

namespace RedDragonGame.Core.Record_s;

public sealed record EffectCancelled(string Title) : TavernEvent;