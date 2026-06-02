using AutoMapper;
using Dto.Music;
using Dto.Music.Requests;
using Entities;
using Shared;

namespace Services;

/// <summary>
/// Crée une musique avec métadonnées et empreintes (administration).
/// </summary>
public class MusicCreationService
{
    private readonly IMusicPersistenceRepository<MusicEntity> _musicRepository;
    private readonly IMapper _mapper;

    public MusicCreationService(
        IMusicPersistenceRepository<MusicEntity> musicRepository,
        IMapper mapper)
    {
        _musicRepository = musicRepository;
        _mapper = mapper;
    }

    public async Task<MusicDto?> CreateAsync(MusicCreateRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(request.Album);
        ArgumentNullException.ThrowIfNull(request.Album.MainArtist);

        var created = await _musicRepository.CreateCatalogAsync(ToCatalogCreate(request));
        return created == null ? null : _mapper.Map<MusicDto>(created);
    }

    private static MusicCatalogCreate ToCatalogCreate(MusicCreateRequest request)
    {
        var albumTitle = string.IsNullOrWhiteSpace(request.Album.Title)
            ? request.Title.Trim()
            : request.Album.Title.Trim();

        var explicitFeaturing = request.FeaturingArtists
            .Select(f => f.Name)
            .Where(n => !string.IsNullOrWhiteSpace(n));

        var (mainArtistName, featuringArtistNames) = ArtistCreditsParser.Normalize(
            request.Album.MainArtist.Name,
            explicitFeaturing);

        return new MusicCatalogCreate
        {
            Title = request.Title,
            Duration = request.Duration,
            AlbumTitle = albumTitle,
            MainArtistName = mainArtistName,
            CoverImageUrl = request.Album.CoverImageUrl ?? string.Empty,
            ReleaseYear = request.Album.ReleaseYear,
            FeaturingArtistNames = featuringArtistNames.ToList(),
            Fingerprints = request.Fingerprints
                .Select(f => new FingerprintCreateData
                {
                    Token = f.Token,
                    AnchorTime = f.AnchorTime,
                })
                .ToList(),
        };
    }
}
