using System.Diagnostics;
using System.Diagnostics.Metrics;

namespace Shared.Observability.Match;

public static class MatchingTelemetry
{
    public const string ActivitySourceName = "SAE.Matching";
    public const string MeterName = "SAE.Matching";

    public static readonly ActivitySource ActivitySource = new(ActivitySourceName, "1.0.0");

    private static readonly Meter Meter = new(MeterName, "1.0.0");

    private static readonly Histogram<double> PhaseDurationSeconds = Meter.CreateHistogram<double>(
        MatchMetrics.PhaseDuration,
        unit: MatchMetrics.PhaseDurationUnit,
        description: "Duration of each music match pipeline phase");

    private static readonly Counter<long> RequestCounter = Meter.CreateCounter<long>(
        MatchMetrics.Requests,
        description: "Music match API requests by HTTP outcome");

    public static MatchPhaseScope TrackPhase(string phase) => new(phase);

    public static void CompleteFind(MatchPhaseScope findPhase, string outcome, int? musicId = null)
    {
        findPhase.Activity?.SetTag("match.outcome", outcome);
        if (musicId.HasValue)
        {
            findPhase.Activity?.SetTag("match.music_id", musicId.Value);
        }

        findPhase.SetOutcome(outcome);
    }

    internal static void RecordPhase(
        string phase,
        double durationSeconds,
        string outcome = MatchOutcomes.PhaseOk)
    {
        PhaseDurationSeconds.Record(
            durationSeconds,
            new TagList
            {
                { "phase", phase },
                { "outcome", outcome },
            });
    }

    public static void RecordRequest(string httpOutcome)
    {
        RequestCounter.Add(1, new TagList { { "outcome", httpOutcome } });
    }
}
