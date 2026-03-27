using Entities;
using StubEntities;
using Services;
using Dto;
using Dto.Query;
using Shared;
using Mappings;

namespace backend.Extensions;

public static class ServicesExtensions
{
    public static IServiceCollection AddAppServices(this IServiceCollection services)
    {
        services.AddAutoMapper(cfg => { }, typeof(MusicProfile), typeof(AlbumProfile), typeof(ArtistProfile));

        services.AddScoped<IMusicRepository<MusicEntity>, StubMusicRepository>();
        services.AddScoped<IMusicRepository<MusicDto>, MusicService>();
        services.AddScoped<IFingerprintsRepository<FingerprintEntity>, StubFingerprintRepository>();
        services.AddScoped<IMatcher<MatchQueryDto>, MatchingService>();
        services.AddScoped<IAuthService<RegisterDto, LoginDto>, AuthService>();

        return services;
    }
}