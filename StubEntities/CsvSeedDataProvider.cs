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
                .DistinctBy(f => (f.Token, f.AnchorTime))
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
        var csvDirectory = StubCsvPathResolver.ResolveCsvDirectory("Fingerprints");
        var csvFiles = Directory
            .GetFiles(csvDirectory, "*.csv", SearchOption.TopDirectoryOnly)
            .OrderBy(path => path, StringComparer.OrdinalIgnoreCase)
            .ToList();

        foreach (var csvPath in csvFiles)
        {
            foreach (var line in File.ReadLines(csvPath))
            {
                if (string.IsNullOrWhiteSpace(line))
                {
                    continue;
                }

                if (line.StartsWith("MusicId", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                var parts = line.Split(',', StringSplitOptions.TrimEntries);
                if (parts.Length < 3)
                {
                    continue;
                }

                if (!int.TryParse(parts[0], NumberStyles.Integer, CultureInfo.InvariantCulture, out var musicId))
                {
                    continue;
                }

                if (!long.TryParse(parts[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out var token))
                {
                    continue;
                }

                if (!int.TryParse(parts[2], NumberStyles.Integer, CultureInfo.InvariantCulture, out var anchorTime))
                {
                    continue;
                }

                yield return new FingerprintEntity
                {
                    MusicId = musicId,
                    Token = token,
                    AnchorTime = anchorTime
                };
            }
        }
    }
}
