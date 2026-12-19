using RedDragonGame.Protocol.Serializate;

namespace RedDragonGame.Protocol.Messages;

/// <summary>Партия окончена. Несколько победителей - ничья.</summary>
public sealed class GameOverMessage
{
    [FieldAndProp(1)] public List<string> WinnerIds { get; set; } = [];
    [FieldAndProp(2)] public List<string> WinnerNames { get; set; } = [];
}
