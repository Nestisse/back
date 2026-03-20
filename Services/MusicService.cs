using Dto;
using Entities;
using Shared;
using AutoMapper;
namespace Services;

public class MusicService : IMusicRepository<MusicDto>
{
    private readonly IMusicRepository<MusicEntity> _musicRepository;
    private readonly IMapper _mapper;

    public MusicService(IMusicRepository<MusicEntity> musicRepository, IMapper mapper)
    {
        _musicRepository = musicRepository;
        _mapper = mapper;
    }
   
    public async Task<MusicDto?> GetById(int id)
    {
        var musicEntity = await _musicRepository.GetById(id);
        return musicEntity == null ? null : _mapper.Map<MusicDto>(musicEntity);
    }

    public async Task<MusicDto?> Insert(MusicDto music)
    {
        var musicEntity = _mapper.Map<MusicEntity>(music);
        var insertedEntity = await _musicRepository.Insert(musicEntity);
        return insertedEntity == null ? null : _mapper.Map<MusicDto>(insertedEntity);
    }
}
