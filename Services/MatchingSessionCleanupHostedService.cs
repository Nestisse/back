using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Shared.Session;

namespace Services;

public class MatchingSessionCleanupHostedService : IHostedService, IDisposable
{
    private readonly ISessionStore _sessionStore;
    private readonly ILogger<MatchingSessionCleanupHostedService> _logger;
    private Timer? _timer;
    private readonly int _cleanupIntervalSeconds;
    private readonly int _maxSessionAgeSeconds;
    private readonly int _maxSessionAgeClosedSeconds;

    public MatchingSessionCleanupHostedService(
        ISessionStore sessionStore,
        ILogger<MatchingSessionCleanupHostedService> logger,
        IOptions<MatchingSessionCleanupOptions> options)
    {
        _sessionStore = sessionStore;
        _logger = logger;
        var opts = options.Value;
        _cleanupIntervalSeconds = opts.CleanupIntervalSeconds;
        _maxSessionAgeSeconds = opts.MaxSessionAgeSeconds;
        _maxSessionAgeClosedSeconds = opts.MaxSessionAgeClosedSeconds;
    }

    public Task StartAsync(CancellationToken cancellationToken)
    {
        _logger.LogInformation("MatchingSessionCleanupHostedService is starting.");

        _timer = new Timer(
            DoWork,
            null,
            TimeSpan.FromSeconds(_cleanupIntervalSeconds),
            TimeSpan.FromSeconds(_cleanupIntervalSeconds));

        return Task.CompletedTask;
    }

    public Task StopAsync(CancellationToken cancellationToken)
    {
        _logger.LogInformation("MatchingSessionCleanupHostedService is stopping.");
        _timer?.Change(Timeout.Infinite, 0);
        return Task.CompletedTask;
    }

    private void DoWork(object? state)
    {
        try
        {
            var toRemove = _sessionStore.GetSessions(
                TimeSpan.FromSeconds(_maxSessionAgeClosedSeconds),
                s => s.Status != SessionStatus.Pending);

            foreach (var sessionId in toRemove)
                _sessionStore.RemoveSession(sessionId);

            var toExpire = _sessionStore.GetSessions(
                TimeSpan.FromSeconds(_maxSessionAgeSeconds),
                s => s.Status == SessionStatus.Pending);

            foreach (var sessionId in toExpire)
                _sessionStore.MarkSessionExpired(sessionId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error in MatchingSessionCleanupHostedService");
        }
    }

    public void Dispose()
    {
        _timer?.Dispose();
    }
}
