namespace Shared.Session;

public interface ISessionStore
{
    Guid CreateSession();
    bool SessionExists(Guid sessionId);
    bool IsSessionTerminal(Guid sessionId);
    bool CancelSession(Guid sessionId);
    bool MarkSessionExpired(Guid sessionId);
    bool RemoveSession(Guid sessionId);
    IEnumerable<Guid> GetSessions(TimeSpan maxAge, Func<MatchingSession, bool>? filter = null);

    /// <summary>
    /// Runs <paramref name="action"/> under the session lock while the session is pending.
    /// Returns null when the session is missing or no longer pending.
    /// </summary>
    TResult? TryWithPendingSession<TResult>(Guid sessionId, Func<MatchingSession, TResult> action);
}
