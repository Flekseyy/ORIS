namespace RedDragonGame.Core.Enum_s;

/// <summary>Виды карт, на которые действует «Игнорирует карту».</summary>
[Flags]
public enum SourceKinds
{
    None = 0,
    Action = 1,
    Condition = 2,
    Event = 4,
    All = 7
}