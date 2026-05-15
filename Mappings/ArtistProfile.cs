using AutoMapper;
using Dto.Music;
using Entities;
namespace Mappings;

public class ArtistProfile : Profile
{
    public ArtistProfile()
    {
        CreateMap<ArtistEntity, ArtistDto>();
        CreateMap<ArtistDto, ArtistEntity>();
    }
}
