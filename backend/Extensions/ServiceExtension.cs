using Entities;
using Services;
using Dto.Auth;
using Dto.Music;
using Dto.Query;
using Shared;
using Mappings;
using Repositories;
using StubEntities;
using Microsoft.Extensions.DependencyInjection;

namespace backend.Extensions;

public static class ServicesExtensions
{
    public static IServiceCollection AddAppServices(this IServiceCollection services, bool useStubs)
    {
        services.AddAutoMapper(cfg => { }, typeof(MusicProfile), typeof(AlbumProfile), typeof(ArtistProfile));

        services.AddScoped<IMusicPersistenceRepository<MusicEntity>>(sp =>
            useStubs ? new StubMusicRepository() : ActivatorUtilities.CreateInstance<MusicRepository>(sp));
        services.AddScoped<IMusicRepository<MusicEntity>>(sp => sp.GetRequiredService<IMusicPersistenceRepository<MusicEntity>>());

        services.AddScoped<MusicService>();
        services.AddScoped<IMusicRepository<MusicDto>>(sp => sp.GetRequiredService<MusicService>());
        services.AddScoped<MusicCreationService>();

        services.AddScoped<IMusicAdminService>(sp =>
            useStubs
                ? ActivatorUtilities.CreateInstance<StubMusicAdminService>(sp)
                : ActivatorUtilities.CreateInstance<MusicAdminService>(sp));

        services.AddScoped<IUserService>(sp =>
            useStubs
                ? ActivatorUtilities.CreateInstance<StubUserService>(sp)
                : ActivatorUtilities.CreateInstance<UserService>(sp));

        services.AddScoped<IAuthService<RegisterDto, LoginDto>>(sp =>
            useStubs
                ? ActivatorUtilities.CreateInstance<StubAuthService>(sp)
                : ActivatorUtilities.CreateInstance<AuthService>(sp));

        services.AddScoped<IFingerprintsRepository<FingerprintEntity>>(sp =>
            useStubs ? new StubFingerprintRepository() : ActivatorUtilities.CreateInstance<FingerprintRepository>(sp));

        services.AddScoped<IAlbumRepository<AlbumEntity>>(sp =>
            useStubs ? new StubAlbumRepository() : ActivatorUtilities.CreateInstance<AlbumRepository>(sp));
        services.AddScoped<IArtistRepository<ArtistEntity>>(sp =>
            useStubs ? new StubArtistRepository() : ActivatorUtilities.CreateInstance<ArtistRepository>(sp));
        services.AddScoped<IAlbumRepository<AlbumEntity, AlbumWithMusicsDto>, AlbumService>();

        services.AddScoped<IMatcher<MatchQueryDto>>(sp =>
            useStubs ? new StubMatcher() : ActivatorUtilities.CreateInstance<MatchingService>(sp));

        return services;
    }
}
