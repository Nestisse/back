using Entities;
using Services;
using Dto;
using Dto.Query;
using Shared;
using Mappings;
using Repositories;

namespace backend.Extensions;

public static class ServicesExtensions
{
    public static IServiceCollection AddAppServices(this IServiceCollection services)
    {
        services.AddAutoMapper(cfg => { }, typeof(MusicProfile), typeof(AlbumProfile), typeof(ArtistProfile));

        services.AddScoped<IArtistRepository, ArtistRepository>();
        services.AddScoped<IAlbumRepository, AlbumRepository>();
        services.AddScoped<IFeaturingArtistRepository, FeaturingArtistRepository>();

        services.AddScoped<IMusicRepository<MusicEntity>, MusicRepository>();
        services.AddScoped<IMusicRepository<MusicDto>, MusicService>();
        services.AddScoped<IFingerprintsRepository<FingerprintEntity>, FingerprintRepository>();
        services.AddScoped<IMatcher<MatchQueryDto>, MatchingService>();
        services.AddScoped<IAuthService<RegisterDto, LoginDto>, AuthService>();
        services.AddScoped<MusicService>();

        return services;
    }
}