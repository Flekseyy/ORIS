using RedDragonGame.Core.Enum_s;

namespace RedDragonGame.Core.Record_s;

/// <summary>Что сейчас решается в окне реакции.</summary>
public sealed record PendingInfo(PendingKind Kind, string OwnerId, string? CardId, string? Title, string? TargetId,
    string WaitingPlayerId, string? DrinkerId);