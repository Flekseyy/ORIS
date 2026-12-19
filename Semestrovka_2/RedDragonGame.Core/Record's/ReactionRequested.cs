using RedDragonGame.Core.Enum_s;
using RedDragonGame.Core.Event_s;

namespace RedDragonGame.Core.Record_s;

/// <summary>Игрока просят ответить (сыграть карту «Всегда» или пасовать)</summary>
public sealed record ReactionRequested(string PlayerId, PendingKind Kind) : TavernEvent;