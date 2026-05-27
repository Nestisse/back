using AutoMapper;
using Dto.Music;
using Dto.Music.Requests;
using Entities;
using Shared;

namespace Services;

public class AlbumService : IAlbumRepository<AlbumEntity, AlbumWithMusicsDto>
{
    private readonly IAlbumRepository<AlbumEntity> _albumRepository;
    private readonly IArtistRepository<ArtistEntity> _artistRepository;
    private readonly IMapper _mapper;

    public AlbumService(
        IAlbumRepository<AlbumEntity> albumRepository,
        IArtistRepository<ArtistEntity> artistRepository,
        IMapper mapper)
    {
        _albumRepository = albumRepository;
        _artistRepository = artistRepository;
        _mapper = mapper;
    }

    public async Task<List<AlbumListItemDto>> ListAsync()
    {
        var albums = await _albumRepository.ListForCatalogAsync();
        return albums.Select(MapToListItem).ToList();
    }

    public async Task<AlbumWithMusicsDto?> GetById(int id)
    {
        var entity = await _albumRepository.GetById(id);
        return entity == null ? null : _mapper.Map<AlbumWithMusicsDto>(entity);
    }

    public async Task<AlbumWithMusicsDto?> GetByIdWithMusics(int id)
    {
        var entity = await _albumRepository.GetByIdWithMusics(id);
        return entity == null ? null : _mapper.Map<AlbumWithMusicsDto>(entity);
    }

    public async Task<AlbumWithMusicsDto?> GetByTitleAndArtistAsync(string title, int artistId)
    {
        var entity = await _albumRepository.GetByTitleAndArtistAsync(title, artistId);
        return entity == null ? null : _mapper.Map<AlbumWithMusicsDto>(entity);
    }

    public async Task<AlbumWithMusicsDto?> Insert(AlbumEntity album)
    {
        var entity = await _albumRepository.Insert(album);
        return entity == null ? null : _mapper.Map<AlbumWithMusicsDto>(entity);
    }

    public async Task<AlbumWithMusicsDto?> UpdateAsync(int id, AlbumUpdateRequest request)
    {
        var existing = await _albumRepository.GetByIdWithMusics(id);
        if (existing == null)
        {
            return null;
        }

        var title = request.Title.Trim();
        var artist = await GetOrCreateArtist(request.MainArtist);

        var conflict = await _albumRepository.GetByTitleAndArtistAsync(title, artist.Id);
        if (conflict != null && conflict.Id != id)
        {
            throw new InvalidOperationException(
                $"An album titled \"{title}\" already exists for artist \"{artist.Name}\".");
        }

        existing.Title = title;
        existing.ArtistId = artist.Id;
        existing.Artist = artist;
        existing.CoverImageUrl = request.CoverImageUrl ?? string.Empty;
        if (request.ReleaseYear.HasValue)
        {
            existing.ReleaseYear = request.ReleaseYear.Value;
        }

        var updated = await _albumRepository.UpdateAsync(existing);
        return updated == null ? null : _mapper.Map<AlbumWithMusicsDto>(updated);
    }

    private static AlbumListItemDto MapToListItem(AlbumEntity album)
    {
        var artist = album.Artist
            ?? throw new InvalidOperationException($"Album {album.Id} is missing artist navigation.");

        return new AlbumListItemDto
        {
            Id = album.Id,
            Title = album.Title,
            Artist = new ArtistDto { Id = artist.Id, Name = artist.Name },
            CoverImageUrl = string.IsNullOrEmpty(album.CoverImageUrl) ? null : album.CoverImageUrl,
            ReleaseYear = album.ReleaseYear,
            MusicCount = album.Musics?.Count ?? 0,
        };
    }

    private async Task<ArtistEntity> GetOrCreateArtist(ArtistNameRequest dto)
    {
        var name = dto.Name.Trim();
        var existing = await _artistRepository.GetByNameAsync(name);
        if (existing != null)
        {
            return existing;
        }

        var inserted = await _artistRepository.Insert(new ArtistEntity { Name = name });
        return inserted ?? throw new InvalidOperationException("Failed to insert artist.");
    }
}
