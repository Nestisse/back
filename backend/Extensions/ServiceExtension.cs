using Entities;
using Services;
using Dto;
using Dto.Query;
using Shared;
using Mappings;
using Repositories;
using StubEntities;

namespace backend.Extensions;

public static class ServicesExtensions
{
    public static IServiceCollection AddAppServices(this IServiceCollection services, bool useStubs)
    {
        services.AddAutoMapper(cfg => { }, typeof(MusicProfile), typeof(AlbumProfile), typeof(ArtistProfile));

        services.AddScoped<IMusicRepository<MusicEntity>>(sp =>
            useStubs ? new StubMusicRepository() : ActivatorUtilities.CreateInstance<MusicRepository>(sp));
        services.AddScoped<IMusicRepository<MusicDto>, MusicService>();
        services.AddScoped<IFingerprintsRepository<FingerprintEntity>>(sp =>
            useStubs ? new StubFingerprintRepository() : ActivatorUtilities.CreateInstance<FingerprintRepository>(sp));

        services.AddScoped<IAlbumRepository<AlbumEntity>>(sp =>
            useStubs ? new StubAlbumRepository() : ActivatorUtilities.CreateInstance<AlbumRepository>(sp));
        services.AddScoped<IArtistRepository<ArtistEntity>>(sp =>
            useStubs ? new StubArtistRepository() : ActivatorUtilities.CreateInstance<ArtistRepository>(sp));
        services.AddScoped<IAlbumRepository<AlbumEntity, AlbumWithMusicsDto>, AlbumService>();

        services.AddScoped<IMatcher<MatchQueryDto>>(sp =>
            useStubs ? new StubMatcher() : ActivatorUtilities.CreateInstance<MatchingService>(sp));

        if (!useStubs)
        {
            services.AddScoped<IAuthService<RegisterDto, LoginDto>, AuthService>();
        }

        return services;
    }
}