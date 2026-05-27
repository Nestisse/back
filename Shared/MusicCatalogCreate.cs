namespace Shared;

/// <summary>
/// Données pour créer un morceau avec album, artistes et fingerprints en une opération atomique.
/// </summary>
public sealed class MusicCatalogCreate
{
    public required string Title { get; init; }

    public int Duration { get; init; }

    public required string AlbumTitle { get; init; }

    public required string MainArtistName { get; init; }

    public string CoverImageUrl { get; init; } = string.Empty;

    public int? ReleaseYear { get; init; }

    public IReadOnlyList<string> FeaturingArtistNames { get; init; } = [];

    public IReadOnlyList<FingerprintCreateData> Fingerprints { get; init; } = [];
}

public sealed class FingerprintCreateData
{
    public long Token { get; init; }

    public int AnchorTime { get; init; }
}
