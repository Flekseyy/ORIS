using System.Net;

namespace MyHttpServer.Interfaces;

/// <summary>Помнит последний URL админки, чтобы после POST
/// можно было вернуться именно туда, а не на корень раздела.</summary>
public interface IReturnUrlService
{
    void Remember(HttpListenerResponse response, string url);
    string? Consume(HttpListenerRequest request);
    string? Read(HttpListenerRequest request);
}