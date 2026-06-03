namespace Shared.Observability.Match;

/// <summary>
/// OpenTelemetry phase names for POST /api/music/match.
/// Keep in sync with observability/dashboards/match-performance.json PromQL filters.
/// </summary>
public static class MatchPhases
{
    public const string Find = "match.find";
    public const string LoadDbFingerprints = "match.load_db_fingerprints";
    public const string ScoreCandidates = "match.score_candidates";
    public const string ApplyRules = "match.apply_rules";
    public const string LoadResultMusic = "match.load_result_music";

    /// <summary>Prometheus/Grafana regex for disjoint leaf phases (excludes <see cref="Find"/>).</summary>
    public const string LeafPhasesPromRegex =
        "match.load_db_fingerprints|match.load_result_music|match.score_candidates|match.apply_rules";
}
