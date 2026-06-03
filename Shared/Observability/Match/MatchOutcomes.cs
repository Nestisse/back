namespace Shared.Observability.Match;

public static class MatchOutcomes
{
    public const string PhaseOk = "ok";
    public const string PhaseNotFound = "not_found";

    public const string HttpSuccess = "success";
    public const string HttpNotFound = "not_found";
    public const string HttpOrphanMatch = "orphan_match";
    public const string HttpError = "error";

    public const string EmptyQuery = "empty_query";
    public const string NoCandidates = "no_candidates";
    public const string NoScore = "no_score";
    public const string BelowMinScore = "below_min_score";
    public const string BelowMinRatio = "below_min_ratio";
    public const string GoldenMatch = "golden_match";
    public const string Found = "found";
}
