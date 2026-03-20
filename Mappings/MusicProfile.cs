using AutoMapper;
using Dto;
using Entities;
namespace Mappings;

public class MusicProfile : Profile
{
    public MusicProfile()
    {
        CreateMap<MusicEntity, MusicDto>();

        CreateMap<MusicDto, MusicEntity>();
    }

}
