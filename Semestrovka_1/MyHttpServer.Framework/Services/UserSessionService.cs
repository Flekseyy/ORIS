using System.Collections.Concurrent;
using System.Security.Cryptography;
using MyHttpServer.Framework.Authentication;
using MyHttpServer.Framework.Interfaces;

namespace MyHttpServer.Framework.Services;

/// <summary>Хранит пользовательские сессии в памяти процесса.</summary>
public sealed class UserSessionService : IUserSessionService
{
    private readonly ConcurrentDictionary<string, SessionInfo> _sessions = new();
    private static readonly TimeSpan SessionLifetime = TimeSpan.FromMinutes(30);

    public string CreateSession(int userId)
    {
        var session = new SessionInfo(userId, DateTimeOffset.UtcNow.Add(SessionLifetime));
        string sessionId;

        do
        {
            sessionId = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32))
                .TrimEnd('=')
                .Replace('+', '-')
                .Replace('/', '_');
        }
        while (!_sessions.TryAdd(sessionId, session));

        return sessionId;
    }

    public int? GetUserId(string? sessionId)
    {
        if (string.IsNullOrWhiteSpace(sessionId))
            return null;

        if (!_sessions.TryGetValue(sessionId, out var session))
            return null;

        if (session.ExpiresAt <= DateTimeOffset.UtcNow)
        {
            _sessions.TryRemove(sessionId, out _);
            return null;
        }

        return session.UserId;
    }

    public void RemoveSession(string? sessionId)
    {
        if (!string.IsNullOrWhiteSpace(sessionId))
            _sessions.TryRemove(sessionId, out _);
    }

    private sealed record SessionInfo(int UserId, DateTimeOffset ExpiresAt);
}
