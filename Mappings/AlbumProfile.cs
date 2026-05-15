using AutoMapper;
using Dto.Music;
using Entities;
namespace Mappings;

public class AlbumProfile : Profile
{
    public AlbumProfile()
    {
        CreateMap<AlbumEntity, AlbumDto>();
        CreateMap<AlbumDto, AlbumEntity>();

        CreateMap<AlbumEntity, AlbumWithMusicsDto>();
        CreateMap<MusicEntity, MusicSummaryDto>();
    }
}
