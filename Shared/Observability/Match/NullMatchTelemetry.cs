using System.Diagnostics;

namespace Shared.Observability.Match;

/// <summary>No-op telemetry when OpenTelemetry export is not configured.</summary>
public sealed class NullMatchTelemetry : IMatchTelemetry
{
    public IMatchPhaseScope TrackPhase(string phase) => NullMatchPhaseScope.Instance;

    public void CompleteFind(IMatchPhaseScope? findPhase, string outcome, int? musicId = null)
    {
        findPhase?.Dispose();
    }

    public void RecordRequest(string httpOutcome)
    {
    }

    private sealed class NullMatchPhaseScope : IMatchPhaseScope
    {
        public static readonly NullMatchPhaseScope Instance = new();

        public Activity? Activity => null;

        public void SetOutcome(string outcome)
        {
        }

        public void Dispose()
        {
        }
    }
}
