using System.Globalization;
using Entities;
using Shared;

namespace StubEntities;

public class StubMusicRepository : IMusicPersistenceRepository<MusicEntity>
{
    private readonly List<MusicEntity> _musics;

    public StubMusicRepository()
    {
        _musics = StubCatalog.Instance.Musics;
    }

    public StubMusicRepository(string csvPath)
    {
        _musics = LoadFromCsv(csvPath);
    }

    public Task<MusicEntity?> GetById(int id)
    {
        var music = _musics.FirstOrDefault(m => m.Id == id);
        return Task.FromResult<MusicEntity?>(music);
    }

    public Task<MusicEntity?> GetByIdReadOnlyAsync(int id) => GetById(id);

    public Task<MusicEntity?> GetByTitleAndAlbumAsync(string title, int albumId)
    {
        var music = _musics.FirstOrDefault(m => m.Title == title && m.AlbumId == albumId);
        return Task.FromResult<MusicEntity?>(music);
    }

    public Task<MusicEntity?> Insert(MusicEntity music)
    {
        var newId = _musics.Count == 0 ? 1 : _musics.Max(m => m.Id) + 1;
        music.Id = newId;
        _musics.Add(music);
        return Task.FromResult<MusicEntity?>(music);
    }

    public Task DeleteAsync(int id)
    {
        _musics.RemoveAll(m => m.Id == id);
        return Task.CompletedTask;
    }

    public Task<MusicEntity?> CreateCatalogAsync(MusicCatalogCreate create)
    {
        ArgumentNullException.ThrowIfNull(create);

        if (create.Fingerprints.Count == 0)
        {
            throw new ArgumentException("At least one fingerprint is required.");
        }

        var catalog = StubCatalog.Instance;
        var title = create.Title.Trim();
        var albumTitle = string.IsNullOrWhiteSpace(create.AlbumTitle)
            ? title
            : create.AlbumTitle.Trim();

        var mainArtistName = create.MainArtistName.Trim();
        var mainArtist = GetOrCreateArtist(catalog, mainArtistName);
        var album = GetOrCreateAlbum(catalog, albumTitle, mainArtist, create.CoverImageUrl, create.ReleaseYear);

        if (_musics.Any(m => m.Title == title && m.AlbumId == album.Id))
        {
            throw new InvalidOperationException(
                $"\"{title}\" already exists on album \"{album.Title}\".");
        }

        var featuringNames = FeaturingArtistNames.Normalize(
            mainArtistName,
            create.FeaturingArtistNames);
        var featuring = featuringNames
            .Select(n => GetOrCreateArtist(catalog, n))
            .ToList();

        var newId = _musics.Count == 0 ? 1 : _musics.Max(m => m.Id) + 1;
        var music = new MusicEntity
        {
            Id = newId,
            Title = title,
            Duration = create.Duration,
            AlbumId = album.Id,
            Album = album,
            FeaturingArtists = featuring,
        };

        _musics.Add(music);
        return Task.FromResult<MusicEntity?>(music);
    }

    private static ArtistEntity GetOrCreateArtist(StubCatalog catalog, string artistName)
    {
        var name = artistName.Trim();
        var key = ArtistCanonical.LookupKey(name);
        var existing = catalog.Artists.FirstOrDefault(a => ArtistCanonical.LookupKey(a.Name) == key);
        if (existing != null)
        {
            var canonical = ArtistCanonical.PickCanonicalName(existing.Name, name);
            if (canonical != existing.Name)
            {
                existing.Name = canonical;
            }

            return existing;
        }

        var newId = catalog.Artists.Count == 0 ? 1 : catalog.Artists.Max(a => a.Id) + 1;
        var artist = new ArtistEntity { Id = newId, Name = name };
        catalog.Artists.Add(artist);
        return artist;
    }

    private static AlbumEntity GetOrCreateAlbum(
        StubCatalog catalog,
        string title,
        ArtistEntity mainArtist,
        string coverImageUrl,
        int? releaseYear)
    {
        var trimmedTitle = title.Trim();
        var existing = catalog.Albums.FirstOrDefault(a =>
            a.Title == trimmedTitle && a.ArtistId == mainArtist.Id);
        if (existing != null)
        {
            return existing;
        }

        var newId = catalog.Albums.Count == 0 ? 1 : catalog.Albums.Max(a => a.Id) + 1;
        var album = new AlbumEntity
        {
            Id = newId,
            Title = trimmedTitle,
            ArtistId = mainArtist.Id,
            Artist = mainArtist,
            CoverImageUrl = coverImageUrl ?? string.Empty,
            ReleaseYear = NormalizeYear(releaseYear),
        };

        catalog.Albums.Add(album);
        mainArtist.Albums.Add(album);
        return album;
    }

    private static int NormalizeYear(int? year)
    {
        var y = year ?? DateTime.UtcNow.Year;
        return Math.Clamp(y, 1800, 3000);
    }

    private static List<MusicEntity> LoadFromCsv(string csvPath)
    {
        return StubCsvLoader.Load(
            csvPath,
            "Id",
            4,
            parts => new MusicEntity
            {
                Id = int.Parse(parts[0], CultureInfo.InvariantCulture),
                Title = parts[1],
                Duration = (int)Math.Round(float.Parse(parts[2], CultureInfo.InvariantCulture)),
                AlbumId = int.Parse(parts[3], CultureInfo.InvariantCulture),
            });
    }
}
