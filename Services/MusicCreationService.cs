using AutoMapper;
using Dto.Music;
using Dto.Music.Requests;
using Entities;
using Microsoft.EntityFrameworkCore;
using Shared;

namespace Services;

/// <summary>
/// Crée une musique avec métadonnées et empreintes (administration).
/// </summary>
public class MusicCreationService
{
    private readonly IMusicPersistenceRepository<MusicEntity> _musicRepo;
    private readonly IArtistRepository<ArtistEntity> _artistRepo;
    private readonly IAlbumRepository<AlbumEntity> _albumRepo;
    private readonly IFingerprintsRepository<FingerprintEntity> _fingerprintRepo;
    private readonly IMapper _mapper;
    private readonly AppDB? _db;

    public MusicCreationService(
        IMusicPersistenceRepository<MusicEntity> musicRepo,
        IArtistRepository<ArtistEntity> artistRepo,
        IAlbumRepository<AlbumEntity> albumRepo,
        IFingerprintsRepository<FingerprintEntity> fingerprintRepo,
        IMapper mapper,
        AppDB? db = null)
    {
        _musicRepo = musicRepo;
        _artistRepo = artistRepo;
        _albumRepo = albumRepo;
        _fingerprintRepo = fingerprintRepo;
        _mapper = mapper;
        _db = db;
    }

    public async Task<MusicDto?> CreateAsync(MusicCreateRequest request)
    {
        if (_db != null)
        {
            await using var tx = await _db.Database.BeginTransactionAsync();
            try
            {
                var result = await CreateCoreAsync(request);
                await tx.CommitAsync();
                return result;
            }
            catch
            {
                await tx.RollbackAsync();
                throw;
            }
        }

        return await CreateCoreAsync(request);
    }

    private async Task<MusicDto?> CreateCoreAsync(MusicCreateRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(request.Album);
        ArgumentNullException.ThrowIfNull(request.Album.MainArtist);

        if (request.Fingerprints == null || request.Fingerprints.Count == 0)
        {
            throw new ArgumentException("At least one fingerprint is required.");
        }

        var title = request.Title.Trim();
        var mainArtist = await GetOrCreateArtist(request.Album.MainArtist);

        var albumTitle = string.IsNullOrWhiteSpace(request.Album.Title)
            ? title
            : request.Album.Title.Trim();

        var album = await GetOrCreateAlbum(albumTitle, mainArtist.Id, request.Album);

        var existing = await _musicRepo.GetByTitleAndAlbumAsync(title, album.Id);
        if (existing != null)
        {
            throw new InvalidOperationException(
                $"\"{title}\" already exists on album \"{album.Title}\".");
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
            FeaturingArtists = featuring,
        };

        MusicEntity? inserted = null;
        try
        {
            inserted = await _musicRepo.Insert(musicEntity)
                ?? throw new InvalidOperationException("Failed to insert music.");

            await InsertFingerprintsAsync(inserted.Id, request.Fingerprints);
            return await MapMusicAsync(inserted.Id);
        }
        catch
        {
            if (inserted != null)
            {
                await _fingerprintRepo.DeleteForMusicAsync(inserted.Id);
                await _musicRepo.DeleteAsync(inserted.Id);
            }

            throw;
        }
    }

    private async Task InsertFingerprintsAsync(int musicId, List<FingerprintCreateItem> fingerprints)
    {
        var entities = fingerprints
            .GroupBy(f => (f.Token, f.AnchorTime))
            .Select(g => g.First())
            .Select(f => new FingerprintEntity
            {
                MusicId = musicId,
                Token = f.Token,
                AnchorTime = f.AnchorTime,
            })
            .ToList();

        if (entities.Count == 0)
        {
            throw new ArgumentException("At least one unique fingerprint is required.");
        }

        await _fingerprintRepo.InsertBatch(entities);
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
            ReleaseYear = NormalizeYear(dto.ReleaseYear),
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
