using Dto.Music;
using Dto.Query;
using Entities;
using Shared;

namespace StubEntities;

public class StubMusicAdminService : IMusicAdminService
{
    private readonly IMusicPersistenceRepository<MusicEntity> _musicRepository;
    private readonly StubCatalog _catalog;

    public StubMusicAdminService(IMusicPersistenceRepository<MusicEntity> musicRepository)
    {
        _musicRepository = musicRepository;
        _catalog = StubCatalog.Instance;
    }

    public Task<PagedResult<MusicDto>> GetAllAsync(MusicQueryDto query)
    {
        var pageSize = Math.Clamp(query.PageSize, 1, 50);
        var page = Math.Max(query.Page, 1);

        IEnumerable<MusicEntity> items = _catalog.Musics;

        if (!string.IsNullOrWhiteSpace(query.Title))
        {
            items = items.Where(m =>
                m.Title.Contains(query.Title, StringComparison.OrdinalIgnoreCase));
        }

        if (query.AlbumId is int albumId)
        {
            items = items.Where(m => m.AlbumId == albumId);
        }

        items = (query.SortBy?.ToLower()) switch
        {
            "duration" => query.Descending
                ? items.OrderByDescending(m => m.Duration)
                : items.OrderBy(m => m.Duration),
            "album" => query.Descending
                ? items.OrderByDescending(m => ResolveAlbumTitle(m.AlbumId))
                : items.OrderBy(m => ResolveAlbumTitle(m.AlbumId)),
            _ => query.Descending
                ? items.OrderByDescending(m => m.Title)
                : items.OrderBy(m => m.Title),
        };

        var totalCount = items.Count();
        var pageItems = items
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(MapToDto)
            .ToList();

        return Task.FromResult(new PagedResult<MusicDto>
        {
            Items = pageItems,
            TotalCount = totalCount,
            Page = page,
            PageSize = pageSize
        });
    }

    public Task<bool> DeleteAsync(int id) => _musicRepository.DeleteAsync(id);

    private string ResolveAlbumTitle(int albumId) =>
        _catalog.Albums.FirstOrDefault(a => a.Id == albumId)?.Title ?? string.Empty;

    private MusicDto MapToDto(MusicEntity music)
    {
        var album = _catalog.Albums.FirstOrDefault(a => a.Id == music.AlbumId);
        var artist = album == null
            ? null
            : _catalog.Artists.FirstOrDefault(a => a.Id == album.ArtistId);

        return new MusicDto
        {
            Id = music.Id,
            Title = music.Title,
            Duration = music.Duration,
            Album = album == null
                ? new AlbumDto { Id = music.AlbumId, Title = string.Empty, CoverImageUrl = string.Empty, ReleaseYear = 0, Artist = new ArtistDto { Id = 0, Name = string.Empty } }
                : new AlbumDto
                {
                    Id = album.Id,
                    Title = album.Title,
                    CoverImageUrl = album.CoverImageUrl,
                    ReleaseYear = album.ReleaseYear,
                    Artist = artist == null
                        ? new ArtistDto { Id = album.ArtistId, Name = string.Empty }
                        : new ArtistDto { Id = artist.Id, Name = artist.Name }
                },
            FeaturingArtists = music.FeaturingArtists
                .Select(a => new ArtistDto { Id = a.Id, Name = a.Name })
                .ToList()
        };
    }
}
