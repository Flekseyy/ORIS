using RedDragonGame.Protocol.Serializate;

namespace RedDragonGame.Protocol.Messages;
/// <summary>
/// Игрок заказывает напиток для указанной цели
/// </summary>
public sealed class OrderDrinkMessage
{
    [FieldAndProp(1)]
    public string TargetId { get; set; } = string.Empty;
}