namespace Services;

/// <summary>
/// Matching thresholds. Defaults below are the single source of truth for the C# fallback;
/// they are overridden by appsettings, which are in turn overridden by environment variables
/// (e.g. <c>Matching__MinimumScore</c> from docker-compose).
/// </summary>
public sealed class MatchingOptions
{
    public const string SectionName = "Matching";

    /// <summary>The music with most matches must have at least this many matches to be accepted.</summary>
    public int MinimumScore { get; set; } = 5;

    /// <summary>The best score must be at least this multiple of the runner-up score to be accepted.</summary>
    public double MinimumWinnerRatio { get; set; } = 1.5;

    /// <summary>If the best score reaches this value, accept it even when the winner ratio is not satisfied.</summary>
    public int GoldenMinimumScore { get; set; } = 50;
}
