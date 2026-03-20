using AutoMapper;
using Dto;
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
