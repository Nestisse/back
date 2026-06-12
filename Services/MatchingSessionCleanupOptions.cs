namespace Services;

public sealed class MatchingSessionCleanupOptions
{
    public const string SectionName = "MatchingSessionCleanup";

    /// <summary>
    /// Pending sessions older than this are marked expired.
    /// </summary>
    public int MaxSessionAgeSeconds { get; set; } = 20;

    /// <summary>
    /// Terminal sessions older than this are removed from memory.
    /// </summary>
    public int MaxSessionAgeClosedSeconds { get; set; } = 10;

    /// <summary>Cleanup runs every N seconds.</summary>
    public int CleanupIntervalSeconds { get; set; } = 30;
}
