using RedDragonGame.Core.Event_s;

namespace RedDragonGame.Core.Record_s;

public sealed record EffectIgnored(string PlayerId, string Title) : TavernEvent;