using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Shared;

namespace Services;

public sealed class FingerprintBlacklistDetectionHostedService : IHostedService, IDisposable
{
    private readonly IBlacklistedTokenRepository _blacklistedTokenRepository;
    private readonly ILogger<FingerprintBlacklistDetectionHostedService> _logger;
    private readonly int _detectionIntervalSeconds;
    private readonly int _minDistinctMusicCount;
    private Timer? _timer;

    public FingerprintBlacklistDetectionHostedService(
        IBlacklistedTokenRepository blacklistedTokenRepository,
        ILogger<FingerprintBlacklistDetectionHostedService> logger,
        IOptions<FingerprintBlacklistOptions> options)
    {
        _blacklistedTokenRepository = blacklistedTokenRepository;
        _logger = logger;
        var opts = options.Value;
        _detectionIntervalSeconds = opts.DetectionIntervalSeconds;
        _minDistinctMusicCount = opts.MinDistinctMusicCount;
    }

    public Task StartAsync(CancellationToken cancellationToken)
    {
        _logger.LogInformation("FingerprintBlacklistDetectionHostedService is starting.");

        _timer = new Timer(
            DoWork,
            null,
            TimeSpan.FromSeconds(_detectionIntervalSeconds),
            TimeSpan.FromSeconds(_detectionIntervalSeconds));

        return Task.CompletedTask;
    }

    public Task StopAsync(CancellationToken cancellationToken)
    {
        _logger.LogInformation("FingerprintBlacklistDetectionHostedService is stopping.");
        _timer?.Change(Timeout.Infinite, 0);
        return Task.CompletedTask;
    }

    private async void DoWork(object? state)
    {
        try
        {
            var inserted = await _blacklistedTokenRepository.DetectNewBlacklistedTokensAsync(
                _minDistinctMusicCount);

            if (inserted > 0)
            {
                _logger.LogInformation(
                    "Blacklisted {Count} new fingerprint token(s) (threshold: {Threshold} distinct musics).",
                    inserted,
                    _minDistinctMusicCount);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error in FingerprintBlacklistDetectionHostedService");
        }
    }

    public void Dispose()
    {
        _timer?.Dispose();
    }
}
