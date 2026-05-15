using AutoMapper;
using Dto;
using Entities;
namespace Mappings;

public class MusicProfile : Profile
{
    public MusicProfile()
    {
        CreateMap<MusicEntity, MusicDto>();

        CreateMap<MusicDto, MusicEntity>()
            .ForMember(d => d.Album, opt => opt.Ignore())
            .ForMember(d => d.AlbumId, opt => opt.MapFrom(s => s.Album.Id))
            .ForMember(d => d.FeaturingArtists, opt => opt.Ignore());
    }

}
