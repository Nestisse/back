namespace Shared.Observability.Match;

/// <summary>
/// OTel instrument names and their Prometheus export counterparts.
/// Histogram with <see cref="PhaseDurationUnit"/> becomes <see cref="PhaseDurationSeconds"/> in Prometheus.
/// Counter becomes <see cref="RequestsTotal"/> (_total suffix).
/// Keep dashboard PromQL in sync - validated in CI via <c>MatchMetricsContractTests</c>.
/// </summary>
public static class MatchMetrics
{
    public const string PhaseDuration = "sae.match.phase.duration";
    public const string PhaseDurationUnit = "s";
    public const string Requests = "sae.match.requests";

    public const string PhaseDurationSeconds = "sae_match_phase_duration_seconds";
    public const string PhaseDurationSecondsBucket = "sae_match_phase_duration_seconds_bucket";
    public const string PhaseDurationSecondsSum = "sae_match_phase_duration_seconds_sum";
    public const string PhaseDurationSecondsCount = "sae_match_phase_duration_seconds_count";
    public const string RequestsTotal = "sae_match_requests_total";
}
