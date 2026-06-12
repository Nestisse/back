using Microsoft.Extensions.Logging;
using Shared.Session;

namespace Services;

public sealed class MatchingSessionStore : ISessionStore
{
    private readonly Dictionary<Guid, MatchingSession> _sessions = [];
    private readonly object _sessionsLock = new();
    private readonly ILogger<MatchingSessionStore> _logger;

    public MatchingSessionStore(ILogger<MatchingSessionStore> logger)
    {
        _logger = logger;
    }

    public Guid CreateSession()
    {
        var session = new MatchingSession();

        lock (_sessionsLock)
        {
            _sessions[session.SessionId] = session;
        }

        _logger.LogInformation("Created matching session: {SessionId}", session.SessionId);
        return session.SessionId;
    }

    public bool SessionExists(Guid sessionId)
    {
        lock (_sessionsLock)
        {
            return _sessions.ContainsKey(sessionId);
        }
    }

    public bool IsSessionTerminal(Guid sessionId)
    {
        lock (_sessionsLock)
        {
            return _sessions.TryGetValue(sessionId, out var session) && session.Status != SessionStatus.Pending;
        }
    }

    public bool CancelSession(Guid sessionId)
    {
        lock (_sessionsLock)
        {
            if (_sessions.TryGetValue(sessionId, out var session) && session.Status == SessionStatus.Pending)
            {
                session.MarkCancelled();
                _logger.LogInformation("Cancelled session: {SessionId}", sessionId);
                return true;
            }

            return false;
        }
    }

    public bool MarkSessionExpired(Guid sessionId)
    {
        lock (_sessionsLock)
        {
            if (_sessions.TryGetValue(sessionId, out var session) && session.Status == SessionStatus.Pending)
            {
                session.MarkExpired();
                _logger.LogInformation("Expired session: {SessionId}", sessionId);
                return true;
            }

            return false;
        }
    }

    public bool RemoveSession(Guid sessionId)
    {
        lock (_sessionsLock)
        {
            if (_sessions.Remove(sessionId))
            {
                _logger.LogInformation("Removed session: {SessionId}", sessionId);
                return true;
            }

            return false;
        }
    }

    public IEnumerable<Guid> GetSessions(TimeSpan maxAge, Func<MatchingSession, bool>? filter = null)
    {
        var expiredSessionIds = new List<Guid>();
        var now = DateTime.UtcNow;

        lock (_sessionsLock)
        {
            foreach (var kvp in _sessions)
            {
                if (now - kvp.Value.CreatedAt > maxAge
                    && (filter == null || filter(kvp.Value)))
                {
                    expiredSessionIds.Add(kvp.Key);
                }
            }
        }

        return expiredSessionIds;
    }

    public TResult? TryWithPendingSession<TResult>(Guid sessionId, Func<MatchingSession, TResult> action)
    {
        lock (_sessionsLock)
        {
            if (!_sessions.TryGetValue(sessionId, out var session) || session.Status != SessionStatus.Pending)
            {
                return default;
            }

            return action(session);
        }
    }
}
