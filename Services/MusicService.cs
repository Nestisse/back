using AutoMapper;
using Dto.Music;
using Entities;
using Shared;

namespace Services;

public class MusicService : IMusicRepository<MusicDto>
{
    private readonly IMusicPersistenceRepository<MusicEntity> _musicRepository;
    private readonly IMapper _mapper;

    public MusicService(IMusicPersistenceRepository<MusicEntity> musicRepository, IMapper mapper)
    {
        _musicRepository = musicRepository;
        _mapper = mapper;
    }

    public async Task<MusicDto?> GetById(int id)
    {
        var musicEntity = await _musicRepository.GetById(id);
        return musicEntity == null ? null : _mapper.Map<MusicDto>(musicEntity);
    }

    public async Task<MusicDto?> GetByIdReadOnlyAsync(int id)
    {
        var musicEntity = await _musicRepository.GetByIdReadOnlyAsync(id);
        return musicEntity == null ? null : _mapper.Map<MusicDto>(musicEntity);
    }

    public async Task<bool> DeleteAsync(int id)
    {
        var musicEntity = await _musicRepository.GetById(id);
        if (musicEntity == null)
        {
            return false;
        }

        await _musicRepository.DeleteAsync(id);
        return true;
    }
}
