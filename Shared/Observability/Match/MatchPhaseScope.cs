using System.Diagnostics;

namespace Shared.Observability.Match;

public sealed class MatchPhaseScope : IDisposable
{
    private readonly Stopwatch _stopwatch = Stopwatch.StartNew();
    private readonly string _phase;
    private string _outcome = MatchOutcomes.PhaseOk;
    private bool _disposed;

    internal MatchPhaseScope(string phase)
    {
        _phase = phase;
        Activity = MatchingTelemetry.ActivitySource.StartActivity(phase, ActivityKind.Internal);
    }

    public Activity? Activity { get; }

    public void SetOutcome(string outcome) => _outcome = outcome;

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        MatchingTelemetry.RecordPhase(_phase, _stopwatch.Elapsed.TotalSeconds, _outcome);
        Activity?.Dispose();
    }
}
