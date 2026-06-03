using System.Diagnostics;
using System.Diagnostics.Metrics;

namespace Shared.Observability.Match;

public sealed class MatchTelemetry : IMatchTelemetry, IDisposable
{
    public const string ActivitySourceName = "SAE.Matching";
    public const string MeterName = "SAE.Matching";

    private readonly ActivitySource _activitySource = new(ActivitySourceName, "1.0.0");
    private readonly Meter _meter = new(MeterName, "1.0.0");
    private readonly Histogram<double> _phaseDurationSeconds;
    private readonly Counter<long> _requestCounter;

    internal ActivitySource ActivitySource => _activitySource;

    public MatchTelemetry()
    {
        _phaseDurationSeconds = _meter.CreateHistogram<double>(
            MatchMetrics.PhaseDuration,
            unit: MatchMetrics.PhaseDurationUnit,
            description: "Duration of each music match pipeline phase");
        _requestCounter = _meter.CreateCounter<long>(
            MatchMetrics.Requests,
            description: "Music match API requests by HTTP outcome");
    }

    public IMatchPhaseScope TrackPhase(string phase) => new MatchPhaseScope(this, phase);

    public void CompleteFind(IMatchPhaseScope? findPhase, string outcome, int? musicId = null)
    {
        if (findPhase is null)
        {
            return;
        }

        findPhase.Activity?.SetTag("match.outcome", outcome);
        if (musicId.HasValue)
        {
            findPhase.Activity?.SetTag("match.music_id", musicId.Value);
        }

        findPhase.SetOutcome(outcome);
    }

    internal void RecordPhase(string phase, double durationSeconds, string outcome)
    {
        _phaseDurationSeconds.Record(
            durationSeconds,
            new TagList
            {
                { "phase", phase },
                { "outcome", outcome },
            });
    }

    public void RecordRequest(string httpOutcome)
    {
        _requestCounter.Add(1, new TagList { { "outcome", httpOutcome } });
    }

    public void Dispose()
    {
        _meter.Dispose();
        _activitySource.Dispose();
    }
}
