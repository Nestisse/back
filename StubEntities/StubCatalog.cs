using System.Globalization;
using Entities;

namespace StubEntities;

internal sealed class StubCatalog
{
    public List<ArtistEntity> Artists { get; }
    public List<AlbumEntity> Albums { get; }
    public List<MusicEntity> Musics { get; }

    private StubCatalog(List<ArtistEntity> artists, List<AlbumEntity> albums, List<MusicEntity> musics)
    {
        Artists = artists;
        Albums = albums;
        Musics = musics;
    }

    private static readonly Lazy<StubCatalog> _instance = new(Load, LazyThreadSafetyMode.ExecutionAndPublication);
    public static StubCatalog Instance => _instance.Value;

    private static StubCatalog Load()
    {
        var artists = StubCsvLoader.Load(
            StubCsvPathResolver.ResolveCsvPath("Artists", "artists.csv"),
            "Id",
            2,
            parts => new ArtistEntity
            {
                Id = int.Parse(parts[0], CultureInfo.InvariantCulture),
                Name = parts[1]
            });

        var albums = StubCsvLoader.Load(
            StubCsvPathResolver.ResolveCsvPath("Albums", "albums.csv"),
            "Id",
            5,
            parts => new AlbumEntity
            {
                Id = int.Parse(parts[0], CultureInfo.InvariantCulture),
                Title = parts[1],
                ArtistId = int.Parse(parts[2], CultureInfo.InvariantCulture),
                CoverImageUrl = parts[3],
                ReleaseYear = int.Parse(parts[4], CultureInfo.InvariantCulture)
            });

        var musics = StubCsvLoader.Load(
            StubCsvPathResolver.ResolveCsvPath("Musics", "musics.csv"),
            "Id",
            4,
            parts => new MusicEntity
            {
                Id = int.Parse(parts[0], CultureInfo.InvariantCulture),
                Title = parts[1],
                Duration = (int)Math.Round(float.Parse(parts[2], CultureInfo.InvariantCulture)),
                AlbumId = int.Parse(parts[3], CultureInfo.InvariantCulture),
                FeaturingArtists = ParseFeaturingArtists(parts.Length >= 5 ? parts[4] : null)
            });

        var artistById = artists.ToDictionary(a => a.Id);
        var albumById = albums.ToDictionary(a => a.Id);

        foreach (var album in albums)
        {
            if (artistById.TryGetValue(album.ArtistId, out var artist))
            {
                album.Artist = artist;
                artist.Albums.Add(album);
            }
        }

        foreach (var music in musics)
        {
            if (albumById.TryGetValue(music.AlbumId, out var album))
            {
                music.Album = album;
                album.Musics.Add(music);
            }
        }

        // resolve featuring artists to actual instances + hydrate both ways
        foreach (var music in musics)
        {
            music.FeaturingArtists = music.FeaturingArtists
                .Select(a => artistById.TryGetValue(a.Id, out var resolved) ? resolved : null)
                .Where(a => a is not null)
                .DistinctBy(a => a!.Id)
                .ToList()!;

            foreach (var artist in music.FeaturingArtists)
                artist.FeaturedOnMusics.Add(music);
        }

        return new StubCatalog(artists, albums, musics);
    }

    private static List<ArtistEntity> ParseFeaturingArtists(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw))
        {
            return new();
        }

        // format: "1;2;3" (artist ids)
        var ids = raw.Split(';', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)
            .Select(x => int.TryParse(x, NumberStyles.Integer, CultureInfo.InvariantCulture, out var v) ? v : (int?)null)
            .Where(v => v.HasValue)
            .Select(v => v!.Value)
            .Distinct()
            .ToList();

        if (ids.Count == 0)
        {
            return new();
        }

        // We'll resolve to actual ArtistEntity instances later by matching Id in the main artist list.
        // Here we just create placeholders (Id only), they'll be replaced after load.
        return ids.Select(id => new ArtistEntity { Id = id, Name = string.Empty }).ToList();
    }
}

