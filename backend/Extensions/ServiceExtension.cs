using Entities;
using Services;
using Services.Matching;
using Dto.Auth;
using Dto.Music;
using Shared;
using Mappings;
using Repositories;
using StubEntities;
using Shared.Session;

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

        services.AddScoped<IFingerprintsRepository<FingerprintEntity>>(sp =>
            useStubs ? new StubFingerprintRepository() : ActivatorUtilities.CreateInstance<FingerprintRepository>(sp));

        services.AddScoped<IAlbumRepository<AlbumEntity>>(sp =>
            useStubs ? new StubAlbumRepository() : ActivatorUtilities.CreateInstance<AlbumRepository>(sp));
        services.AddScoped<IArtistRepository<ArtistEntity>>(sp =>
            useStubs ? new StubArtistRepository() : ActivatorUtilities.CreateInstance<ArtistRepository>(sp));
        services.AddScoped<AlbumService>();
        services.AddScoped<IAlbumRepository<AlbumEntity, AlbumWithMusicsDto>>(sp =>
            sp.GetRequiredService<AlbumService>());

        // Matching services
        services.AddSingleton<ISessionStore, MatchingSessionStore>();
        services.AddSingleton<VoteBasedMatcher>();
        services.AddSingleton<MatchRuleEvaluator>();
        services.AddScoped<IBatchMatchingService, BatchMatchingOrchestrator>();
        services.AddHostedService<MatchingSessionCleanupHostedService>();

        if (!useStubs)
        {
            services.AddScoped<IAuthService<RegisterDto, LoginDto>, AuthService>();
        }

        return services;
    }
}
