using AutoMapper;
using Dto.Music;
using Entities;
namespace Mappings;

public class MusicProfile : Profile
{
    public MusicProfile()
    {
        CreateMap<MusicEntity, MusicDto>();
    }

}
