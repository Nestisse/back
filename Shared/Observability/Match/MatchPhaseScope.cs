using System.Diagnostics;

namespace Shared.Observability.Match;

internal sealed class MatchPhaseScope : IMatchPhaseScope
{
    private readonly MatchTelemetry _telemetry;
    private readonly Stopwatch _stopwatch = Stopwatch.StartNew();
    private readonly string _phase;
    private string _outcome = MatchOutcomes.PhaseOk;
    private bool _disposed;

    internal MatchPhaseScope(MatchTelemetry telemetry, string phase)
    {
        _telemetry = telemetry;
        _phase = phase;
        Activity = _telemetry.ActivitySource.StartActivity(phase, ActivityKind.Internal);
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
        _telemetry.RecordPhase(_phase, _stopwatch.Elapsed.TotalSeconds, _outcome);
        Activity?.Dispose();
    }
}
