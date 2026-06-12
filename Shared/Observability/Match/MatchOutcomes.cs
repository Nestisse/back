namespace Shared.Observability.Match;

/// <summary>Outcome tag values for the per-phase duration histogram (leaf phases).</summary>
public static class PhaseOutcomes
{
    public const string Ok = "ok";
    public const string NotFound = "not_found";
}

/// <summary>Outcome tag values for the <c>sae.match.requests</c> counter (HTTP result of POST /api/music/match).</summary>
public static class HttpOutcomes
{
    public const string Success = "success";
    public const string NotFound = "not_found";
    public const string OrphanMatch = "orphan_match";
    public const string Error = "error";
}

/// <summary>
/// Business decision of the matching pipeline. Recorded as the outcome of the
/// <see cref="MatchPhases.Find"/> and <see cref="MatchPhases.ApplyRules"/> phases.
/// </summary>
public static class RuleOutcomes
{
    public const string EmptyQuery = "empty_query";
    public const string NoCandidates = "no_candidates";
    public const string NoScore = "no_score";
    public const string BelowMinScore = "below_min_score";
    public const string BelowMinRatio = "below_min_ratio";
    public const string GoldenMatch = "golden_match";
    public const string Found = "found";
    public const string Accumulating = "accumulating";
    public const string SessionClosed = "session_closed";
}
