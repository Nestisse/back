using System.Globalization;
using Entities;

namespace StubEntities;

public sealed class CsvSeedData
{
    public required List<ArtistEntity> Artists { get; init; }
    public required List<AlbumEntity> Albums { get; init; }
    public required List<MusicEntity> Musics { get; init; }
    public required List<FingerprintEntity> Fingerprints { get; init; }
}

public sealed class CsvCoreSeedData
{
    public required List<ArtistEntity> Artists { get; init; }
    public required List<AlbumEntity> Albums { get; init; }
    public required List<MusicEntity> Musics { get; init; }
}

public static class CsvSeedDataProvider
{
    public static CsvSeedData Load()
    {
        var coreData = LoadCoreData();
        return new CsvSeedData
        {
            Artists = coreData.Artists,
            Albums = coreData.Albums,
            Musics = coreData.Musics,
            Fingerprints = StreamFingerprints()
                .DistinctBy(f => (f.MusicId, f.Token, f.AnchorTime))
                .ToList()
        };
    }

    public static CsvCoreSeedData LoadCoreData()
    {
        var catalog = StubCatalog.Instance;

        var artists = catalog.Artists
            .Select(a => new ArtistEntity
            {
                Id = a.Id,
                Name = a.Name
            })
            .ToList();

        var albums = catalog.Albums
            .Select(a => new AlbumEntity
            {
                Id = a.Id,
                Title = a.Title,
                ArtistId = a.ArtistId,
                CoverImageUrl = a.CoverImageUrl,
                ReleaseYear = a.ReleaseYear
            })
            .ToList();

        var artistsById = artists.ToDictionary(a => a.Id);

        var musics = catalog.Musics
            .Select(m => new MusicEntity
            {
                Id = m.Id,
                Title = m.Title,
                Duration = m.Duration,
                AlbumId = m.AlbumId,
                FeaturingArtists = m.FeaturingArtists
                    .Select(a => artistsById.TryGetValue(a.Id, out var featuredArtist) ? featuredArtist : null)
                    .Where(a => a is not null)
                    .Cast<ArtistEntity>()
                    .ToList()
            })
            .ToList();

        return new CsvCoreSeedData
        {
            Artists = artists,
            Albums = albums,
            Musics = musics
        };
    }

    public static IEnumerable<FingerprintEntity> StreamFingerprints()
    {
        foreach (var row in FingerprintCsvParser.StreamRows())
        {
            yield return new FingerprintEntity
            {
                MusicId = row.MusicId,
                Token = row.Token,
                AnchorTime = row.AnchorTime,
            };
        }
    }
}
