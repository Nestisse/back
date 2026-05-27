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
