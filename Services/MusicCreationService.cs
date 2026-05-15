using AutoMapper;
using Dto.Music;
using Dto.Music.Requests;
using Entities;
using Shared;

namespace Services;

/// <summary>
/// Crée une musique avec métadonnées et empreintes sans exposer d'identifiants serveur en entrée.
/// </summary>
/// <remarks>
/// <para>Résolution « album existant » : le couple <c>(nom de l'artiste principal, titre d'album)</c>
/// doit correspondre à une ligne en base (pas d'id album dans la requête). Si l'album existe pour cet artiste,
/// la piste est ajoutée dessus.</para>
/// <para>Si l'artiste n'existe pas, il est créé. Si l'album n'existe pas pour cet artiste, il est créé.</para>
/// <para>Titre d'album vide ou uniquement des espaces : le titre du morceau sert de titre d'album (comportement « single »).</para>
/// <para>Doublon (même titre de morceau + même album) : renvoie la musique existante sans ajouter de nouvelles empreintes.</para>
/// </remarks>
public class MusicCreationService
{
    private readonly IMusicPersistenceRepository<MusicEntity> _musicRepo;
    private readonly IArtistRepository<ArtistEntity> _artistRepo;
    private readonly IAlbumRepository<AlbumEntity> _albumRepo;
    private readonly IFingerprintsRepository<FingerprintEntity> _fingerprintRepo;
    private readonly IMapper _mapper;

    public MusicCreationService(
        IMusicPersistenceRepository<MusicEntity> musicRepo,
        IArtistRepository<ArtistEntity> artistRepo,
        IAlbumRepository<AlbumEntity> albumRepo,
        IFingerprintsRepository<FingerprintEntity> fingerprintRepo,
        IMapper mapper)
    {
        _musicRepo = musicRepo;
        _artistRepo = artistRepo;
        _albumRepo = albumRepo;
        _fingerprintRepo = fingerprintRepo;
        _mapper = mapper;
    }

    public async Task<MusicDto?> CreateAsync(MusicCreateRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(request.Album);
        ArgumentNullException.ThrowIfNull(request.Album.MainArtist);

        var title = request.Title.Trim();
        var mainArtist = await GetOrCreateArtist(request.Album.MainArtist);

        var albumTitle = string.IsNullOrWhiteSpace(request.Album.Title)
            ? title
            : request.Album.Title.Trim();

        var album = await GetOrCreateAlbum(albumTitle, mainArtist.Id, request.Album);

        var existing = await _musicRepo.GetByTitleAndAlbumAsync(title, album.Id);
        if (existing != null)
        {
            return await MapMusicAsync(existing.Id);
        }

        var featuring = new List<ArtistEntity>();
        foreach (var feat in request.FeaturingArtists)
        {
            featuring.Add(await GetOrCreateArtist(feat));
        }

        var musicEntity = new MusicEntity
        {
            Title = title,
            Duration = request.Duration,
            AlbumId = album.Id,
            FeaturingArtists = featuring
        };

        var inserted = await _musicRepo.Insert(musicEntity)
            ?? throw new InvalidOperationException("Failed to insert music.");

        var fingerprints = request.Fingerprints.Select(f => new FingerprintEntity
        {
            MusicId = inserted.Id,
            Token = f.Token,
            AnchorTime = f.AnchorTime
        }).ToList();

        await _fingerprintRepo.InsertBatch(fingerprints);

        return await MapMusicAsync(inserted.Id);
    }

    private async Task<MusicDto?> MapMusicAsync(int musicId)
    {
        var entity = await _musicRepo.GetById(musicId);
        return entity == null ? null : _mapper.Map<MusicDto>(entity);
    }

    private async Task<ArtistEntity> GetOrCreateArtist(ArtistNameRequest dto)
    {
        var name = dto.Name.Trim();
        var existing = await _artistRepo.GetByNameAsync(name);
        if (existing != null)
        {
            return existing;
        }

        var inserted = await _artistRepo.Insert(new ArtistEntity { Name = name });
        return inserted ?? throw new InvalidOperationException("Failed to insert artist.");
    }

    private async Task<AlbumEntity> GetOrCreateAlbum(string title, int artistId, AlbumCreateRequest dto)
    {
        var existing = await _albumRepo.GetByTitleAndArtistAsync(title, artistId);
        if (existing != null)
        {
            return existing;
        }

        var album = new AlbumEntity
        {
            Title = title,
            ArtistId = artistId,
            CoverImageUrl = dto.CoverImageUrl ?? string.Empty,
            ReleaseYear = NormalizeYear(dto.ReleaseYear)
        };

        var inserted = await _albumRepo.Insert(album);
        return inserted ?? throw new InvalidOperationException("Failed to insert album.");
    }

    private static int NormalizeYear(int? year)
    {
        var y = year ?? DateTime.UtcNow.Year;
        return Math.Clamp(y, 1800, 3000);
    }
}
