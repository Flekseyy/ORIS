using System.Net;

namespace MyHttpServer.Framework.Authentication;

/// <summary>
/// Cookie с идентификатором сессии. В браузере хранится только случайный sessionId, данные сессии (userId, срок)
/// лежат на сервере в IUserSessionService. Cookie без Max-Age живёт до закрытия браузера, срок действия проверяет сервер
/// </summary>
public static class SessionCookie
{
    private const string Name = "sessionId";

    public static string? Read(HttpListenerRequest request)
        => request.Cookies[Name]?.Value;
    
    public static void Set(HttpListenerContext context, string sessionId)
    {
        var value = $"{Name}={sessionId}; Path=/; HttpOnly; SameSite=Lax";
        if (context.Request.IsSecureConnection) value += "; Secure";
        
        context.Response.AppendHeader("Set-Cookie", value);
    }
    public static void Clear(HttpListenerContext context)
    {
        context.Response.AppendHeader("Set-Cookie",
            $"{Name}=; Path=/; HttpOnly; SameSite=Lax; Max-Age=0; Expires=Thu, 01 Jan 1970 00:00:00 GMT");
    }
}