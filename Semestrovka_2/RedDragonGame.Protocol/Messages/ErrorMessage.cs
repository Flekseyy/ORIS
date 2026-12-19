using RedDragonGame.Protocol.Serializate;

namespace RedDragonGame.Protocol.Messages;

/// <summary>
/// Сообщение об ошибке, которое сервер отправляет клиенту  
/// </summary>
public sealed class ErrorMessage
{
    [FieldAndProp(1)]
    public int Code { get; set; }

    [FieldAndProp(2)]
    public string Text { get; set; } = string.Empty;
}