namespace Services;

public sealed class FingerprintBlacklistOptions
{
    public const string SectionName = "FingerprintBlacklist";

    public int MinDistinctMusicCount { get; set; } = 100; // 100 distinct musics

    public int DetectionIntervalSeconds { get; set; } = 86400; // 24 hours
}
