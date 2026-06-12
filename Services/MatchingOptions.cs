namespace Services;

/// <summary>
/// Matching thresholds. Defaults below are the single source of truth for the C# fallback;
/// they are overridden by appsettings, which are in turn overridden by environment variables
/// (e.g. <c>Matching__MinimumScore</c> from docker-compose).
/// </summary>
public sealed class MatchingOptions
{
    public const string SectionName = "Matching";

    /// <summary>Minimum cumulative score required before evaluating acceptance rules.</summary>
    public int MinimumScore { get; set; } = 50;

    /// <summary>The best score must be at least this multiple of the runner-up score to be accepted.</summary>
    public double MinimumWinnerRatio { get; set; } = 1.4;

    /// <summary>Accept the best match when this cumulative score is reached, even if the winner ratio is not satisfied.</summary>
    public int GoldenMinimumScore { get; set; } = 90;
}
