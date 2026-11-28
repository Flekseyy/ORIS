using System.Net;
using System.Text.Json;
using MyHttpServer.DTO_S;
using MyHttpServer.Interfaces;

namespace MyHttpServer.Services;

public sealed class FilterCookieService : IFilterCookieService
{
    private const string CookieName = "card_filters";
    private static readonly TimeSpan Lifetime = TimeSpan.FromDays(30);

    private static readonly JsonSerializerOptions JsonOpts = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull
    };

    public CardSearchQuery? Read(HttpListenerRequest request)
    {
        var cookie = request.Cookies[CookieName];
        if (cookie is null || string.IsNullOrWhiteSpace(cookie.Value)) return null;
        try
        {
            return JsonSerializer.Deserialize<CardSearchQuery>(
                Uri.UnescapeDataString(cookie.Value), JsonOpts);
        }
        catch
        {
            return null;
        }
    }

    public void Write(HttpListenerResponse response, CardSearchQuery query)
    {
        var json = JsonSerializer.Serialize(query, JsonOpts);
        var encoded = Uri.EscapeDataString(json);
        response.AppendHeader("Set-Cookie",
            $"{CookieName}={encoded}; Path=/; HttpOnly; SameSite=Lax; Max-Age={(int)Lifetime.TotalSeconds}");
    }

    public void Clear(HttpListenerResponse response)
    {
        response.AppendHeader("Set-Cookie",
            $"{CookieName}=; Path=/; HttpOnly; SameSite=Lax; Max-Age=0; Expires=Thu, 01 Jan 1970 00:00:00 GMT");
    }
}