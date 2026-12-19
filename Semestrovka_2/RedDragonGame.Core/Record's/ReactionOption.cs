namespace RedDragonGame.Core.Record_s;

/// <summary>Что игрок может сыграть в ответ прямо сейчас</summary>
public sealed record ReactionOption(int CardUid, int Mode, bool NeedsTarget);