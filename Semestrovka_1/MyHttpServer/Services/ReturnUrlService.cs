using System.Net;
using MyHttpServer.Interfaces;

namespace MyHttpServer.Services;

public sealed class ReturnUrlService : IReturnUrlService
{
    private const string CookieName = "admin_return";
    private static readonly TimeSpan Lifetime = TimeSpan.FromMinutes(10);

    public void Remember(HttpListenerResponse response, string url)
    {
        if (string.IsNullOrWhiteSpace(url) || !url.StartsWith("/admin")) return;
        var encoded = Uri.EscapeDataString(url);
        response.AppendHeader("Set-Cookie",
            $"{CookieName}={encoded}; Path=/; HttpOnly; SameSite=Lax; Max-Age={(int)Lifetime.TotalSeconds}");
    }

    public string? Read(HttpListenerRequest request)
    {
        var cookie = request.Cookies[CookieName];
        if (cookie is null || string.IsNullOrEmpty(cookie.Value)) return null;
        try
        {
            return Uri.UnescapeDataString(cookie.Value);
        }
        catch
        {
            return null;
        }
    }

    public string? Consume(HttpListenerRequest request)
    {
        var url = Read(request);
        return url;
    }
}