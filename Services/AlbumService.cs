using AutoMapper;
using Dto.Music;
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
}

