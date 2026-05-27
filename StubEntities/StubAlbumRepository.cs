using System.Globalization;
using Entities;
using Shared;

namespace StubEntities;

public class StubAlbumRepository : IAlbumRepository<AlbumEntity>
{
    private readonly List<AlbumEntity> _albums;

    public StubAlbumRepository()
    {
        _albums = StubCatalog.Instance.Albums;
    }

    public StubAlbumRepository(string csvPath)
    {
        _albums = LoadFromCsv(csvPath);
    }

    public Task<AlbumEntity?> GetById(int id)
    {
        var album = _albums.FirstOrDefault(a => a.Id == id);
        return Task.FromResult<AlbumEntity?>(album);
    }

    public Task<AlbumEntity?> GetByIdWithMusics(int id)
    {
        // Musics/Artist navigation is already hydrated in StubCatalog.
        return GetById(id);
    }

    public Task<AlbumEntity?> GetByTitleAndArtistAsync(string title, int artistId)
    {
        var album = _albums.FirstOrDefault(a => a.Title == title && a.ArtistId == artistId);
        return Task.FromResult<AlbumEntity?>(album);
    }

    public Task<AlbumEntity?> Insert(AlbumEntity album)
    {
        var newId = _albums.Count == 0 ? 1 : _albums.Max(a => a.Id) + 1;
        album.Id = newId;
        _albums.Add(album);
        return Task.FromResult<AlbumEntity?>(album);
    }

    public Task<List<AlbumEntity>> ListForCatalogAsync()
    {
        var list = _albums
            .OrderBy(a => a.Artist?.Name ?? string.Empty, StringComparer.OrdinalIgnoreCase)
            .ThenBy(a => a.Title, StringComparer.OrdinalIgnoreCase)
            .ToList();
        return Task.FromResult(list);
    }

    public Task<AlbumEntity?> UpdateAsync(AlbumEntity album)
    {
        var existing = _albums.FirstOrDefault(a => a.Id == album.Id);
        if (existing == null)
        {
            return Task.FromResult<AlbumEntity?>(null);
        }

        existing.Title = album.Title;
        existing.ArtistId = album.ArtistId;
        existing.CoverImageUrl = album.CoverImageUrl;
        existing.ReleaseYear = album.ReleaseYear;
        return Task.FromResult<AlbumEntity?>(existing);
    }

    public Task<AlbumEntity?> UpdateCatalogAsync(
        int id,
        string title,
        string mainArtistName,
        string coverImageUrl,
        int? releaseYear)
    {
        var existing = _albums.FirstOrDefault(a => a.Id == id);
        if (existing == null)
        {
            return Task.FromResult<AlbumEntity?>(null);
        }

        var trimmedTitle = title.Trim();
        var artist = GetOrCreateArtist(mainArtistName);

        var conflict = _albums.FirstOrDefault(a =>
            a.Title == trimmedTitle && a.ArtistId == artist.Id);
        if (conflict != null && conflict.Id != id)
        {
            throw new InvalidOperationException(
                $"An album titled \"{trimmedTitle}\" already exists for artist \"{artist.Name}\".");
        }

        existing.Title = trimmedTitle;
        existing.ArtistId = artist.Id;
        existing.Artist = artist;
        existing.CoverImageUrl = coverImageUrl;
        if (releaseYear.HasValue)
        {
            existing.ReleaseYear = releaseYear.Value;
        }

        return Task.FromResult<AlbumEntity?>(existing);
    }

    public Task<bool> DeleteAsync(int id) => Task.FromResult(TryDeleteAlbum(id));

    public Task<AlbumBulkDeleteResult> DeleteManyAsync(IReadOnlyList<int> ids)
    {
        var deleted = new List<int>();
        var notFound = new List<int>();

        foreach (var id in ids.Distinct())
        {
            if (TryDeleteAlbum(id))
            {
                deleted.Add(id);
            }
            else
            {
                notFound.Add(id);
            }
        }

        return Task.FromResult(new AlbumBulkDeleteResult
        {
            DeletedIds = deleted,
            NotFoundIds = notFound,
        });
    }

    private bool TryDeleteAlbum(int id)
    {
        var album = _albums.FirstOrDefault(a => a.Id == id);
        if (album == null)
        {
            return false;
        }

        var artistId = album.ArtistId;
        var catalog = StubCatalog.Instance;

        var musicIds = catalog.Musics.Where(m => m.AlbumId == id).Select(m => m.Id).ToHashSet();
        catalog.Musics.RemoveAll(m => musicIds.Contains(m.Id));

        if (album.Artist != null)
        {
            album.Artist.Albums.Remove(album);
        }

        _albums.Remove(album);

        var artistHasOtherAlbums = _albums.Any(a => a.ArtistId == artistId);
        if (!artistHasOtherAlbums)
        {
            var stillFeatured = catalog.Musics.Any(m =>
                m.FeaturingArtists.Any(a => a.Id == artistId));

            if (!stillFeatured)
            {
                var artist = catalog.Artists.FirstOrDefault(a => a.Id == artistId);
                if (artist != null)
                {
                    catalog.Artists.Remove(artist);
                }
            }
        }

        return true;
    }

    private static ArtistEntity GetOrCreateArtist(string mainArtistName)
    {
        var name = mainArtistName.Trim();
        var catalog = StubCatalog.Instance;
        var existing = catalog.Artists.FirstOrDefault(a => a.Name == name);
        if (existing != null)
        {
            return existing;
        }

        var newId = catalog.Artists.Count == 0 ? 1 : catalog.Artists.Max(a => a.Id) + 1;
        var artist = new ArtistEntity { Id = newId, Name = name };
        catalog.Artists.Add(artist);
        return artist;
    }

    private static List<AlbumEntity> LoadFromCsv(string csvPath)
    {
        return StubCsvLoader.Load(
            csvPath,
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
    }
}
