using RedDragonGame.Protocol.Serializate;

namespace RedDragonGame.Protocol.Messages;

/// <summary>
/// Ответ в окне реакции. CardId = 0 - отказаться отвечать;
/// иначе сыграть карту «Всегда»
/// </summary>
public sealed class RespondMessage
{
    [FieldAndProp(1)] public int CardId { get; set; }
    [FieldAndProp(2)] public int Mode { get; set; }
    [FieldAndProp(3)] public string TargetId { get; set; } = string.Empty;
}
