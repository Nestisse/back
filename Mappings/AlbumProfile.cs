using AutoMapper;
using Dto;
using Entities;
namespace Mappings;

public class AlbumProfile : Profile
{
    public AlbumProfile()
    {
        CreateMap<AlbumEntity, AlbumDto>();
        CreateMap<AlbumDto, AlbumEntity>();
    }
}
