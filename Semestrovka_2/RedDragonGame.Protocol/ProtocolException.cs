namespace RedDragonGame.Protocol;


/// <summary>
/// Представляет ошибку при обработке сетевого протокола
/// </summary>
public class ProtocolException : Exception
{
    public ProtocolException(string message)
        : base(message)
    {
    }

    public ProtocolException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}