using AutoMapper;
using Dto.Music;
using Dto.Music.Requests;
using Entities;
using Shared;

namespace Services;

public class AlbumService : IAlbumRepository<AlbumEntity, AlbumWithMusicsDto>
{
    private readonly IAlbumRepository<AlbumEntity> _albumRepository;
    private readonly IMapper _mapper;

    public AlbumService(IAlbumRepository<AlbumEntity> albumRepository, IMapper mapper)
    {
        _albumRepository = albumRepository;
        _mapper = mapper;
    }

    public async Task<AlbumListPageDto> ListPageAsync(AlbumCatalogQuery query)
    {
        var page = await _albumRepository.ListForCatalogPageAsync(query);
        var musicTotalCount = await _albumRepository.CountMusicsAsync();
        return new AlbumListPageDto
        {
            Items = page.Items.Select(MapToListItem).ToList(),
            TotalCount = page.TotalCount,
            MusicTotalCount = musicTotalCount,
            Page = page.Page,
            PageSize = page.PageSize,
            TotalPages = page.TotalPages,
        };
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
        var updated = await _albumRepository.UpdateCatalogAsync(
            id,
            request.Title,
            request.MainArtist.Name,
            request.CoverImageUrl ?? string.Empty,
            request.ReleaseYear);

        return updated == null ? null : _mapper.Map<AlbumWithMusicsDto>(updated);
    }

    public Task<bool> DeleteAsync(int id) => _albumRepository.DeleteAsync(id);

    public async Task<AlbumBulkDeleteResult> DeleteManyAsync(IReadOnlyList<int> ids)
    {
        return await _albumRepository.DeleteManyAsync(ids);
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
}
