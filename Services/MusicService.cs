using Entities;
using Dto;
using Microsoft.EntityFrameworkCore;
using Shared;
using AutoMapper;
using Repositories;

namespace Services;

public class MusicService : IMusicRepository<MusicDto>
{
    private readonly IArtistRepository _artistRepo;
    private readonly IAlbumRepository _albumRepo;
    private readonly IMusicRepository<MusicEntity> _musicRepo;
    private readonly IFingerprintsRepository<FingerprintEntity> _fingerprintRepo;
    private readonly IFeaturingArtistRepository _featuringRepo;
    private readonly IMapper _mapper;

    public MusicService(
        IArtistRepository artistRepo,
        IAlbumRepository albumRepo,
        IMusicRepository<MusicEntity> musicRepo,
        IFingerprintsRepository<FingerprintEntity> fingerprintRepo,
        IFeaturingArtistRepository featuringRepo,
        IMapper mapper)
    {
        _artistRepo = artistRepo;
        _albumRepo = albumRepo;
        _musicRepo = musicRepo;
        _fingerprintRepo = fingerprintRepo;
        _featuringRepo = featuringRepo;
        _mapper = mapper;
    }

    // Méthode d'ajout principale
    public async Task<MusicEntity> AddMusicWithFingerprintsAsync(MusicUploadDto request)
    {
        if (request == null || request.Music == null) throw new ArgumentNullException(nameof(request));

        // Raccourci pour lire les métadonnées plus facilement
        var musicData = request.Music;
        var albumData = musicData.Album;

        // Recherche ou création de l'artiste principal
        var mainArtist = await GetArtist(albumData.MainArtist.Name) ?? await CreateArtist(albumData.MainArtist);

        // Recherche ou création de l'album
        var album = await GetAlbum(albumData.Title ?? musicData.Title, mainArtist.Id)
                    ?? await CreateAlbum(albumData, mainArtist.Id, musicData.Title);

        // Recherche de la musique
        var existingMusic = await GetMusic(musicData.Title, album.Id);
        bool isNewMusic = existingMusic == null; // Flag

        // Si la musique recherchée n'existe pas, on la crée
        var insertedMusic = existingMusic ?? await CreateMusic(musicData.Title, album.Id);

        // Si la musique recherchée existe déjà, on la retourne
        if (!isNewMusic)
        {
            return insertedMusic;
        }

        // Gestion des éventuels featurings
        await ManageFeaturings(musicData.FeaturingArtists, insertedMusic.Id);

        // Gestion des fingerprints
        if (request.Fingerprints == null || !request.Fingerprints.Any())
        {
            throw new ArgumentException("At least one fingerprint is required.");
        }

        var fingerprints = request.Fingerprints.Select(f => new FingerprintEntity
        {
            MusicId = insertedMusic.Id,
            Token = f.Token,
            AnchorTime = f.AnchorTime
        }).ToList();

        await _fingerprintRepo.AddRangeAsync(fingerprints);

        return insertedMusic;
    }

    // Gestion de l'artiste (récupération si non null)
    private async Task<ArtistEntity?> GetArtist(string artistName)
    {
        // On cherche l'artiste par son nom exact
        return await _artistRepo.GetByNameAsync(artistName);
    }
    private async Task<ArtistEntity> CreateArtist(ArtistDto artistDto)
    {
        // On utilise l'objet complet pour créer l'entité
        var newArtist = new ArtistEntity
        {
            Name = artistDto.Name
        };

        return await _artistRepo.Insert(newArtist);
    }

    // Gestion de l'album (récupération si non null)
    private async Task<AlbumEntity?> GetAlbum(string title, int artistId)
    {
        // On cherche l'album par son titre ET l'ID de son artiste principal
        return await _albumRepo.GetByTitleAndArtistAsync(title, artistId);
    }
    private async Task<AlbumEntity> CreateAlbum(AlbumDto albumDto, int artistId, string musicTitle)
    {
        /* 
        C'est un single si :
          - Aucun album n'a été envoyé
          - L'album n'a pas de titre
          - Le type est explicitement "Single"
        */
        bool isSingle = albumDto == null || string.IsNullOrEmpty(albumDto.Title) || albumDto.Type == AlbumType.Single;

        var newAlbum = new AlbumEntity
        {
            // Si c'est un single, l'album prend le nom de la musique
            Title = isSingle ? musicTitle : albumDto.Title,
            Type = isSingle ? AlbumType.Single : AlbumType.Album,
            Year = albumDto?.Year ?? DateTime.Now.Year,
            CoverPath = albumDto?.CoverPath ?? "default_cover.jpg",
            ArtistId = artistId
        };

        return await _albumRepo.Insert(newAlbum);
    }

    // Gestion de la musique (récupération si non null)
    private async Task<MusicEntity?> GetMusic(string title, int albumId)
    {
        return await _musicRepo.GetByTitleAndAlbumAsync(title, albumId);
    }
    private async Task<MusicEntity> CreateMusic(string title, int albumId)
    {
        var music = new MusicEntity
        {
            Title = title,
            AlbumId = albumId
        };
        var result = await _musicRepo.Insert(music);

        if (result == null) throw new InvalidOperationException("Failed to insert the music.");
        return result;
    }

    // Gestion des featurings (si la liste n'est pas nulle)
    private async Task ManageFeaturings(List<ArtistDto> featuringArtists, int musicId)
    {
        // S'il n'y a pas de featurings, on quitte la méthode directement
        if (featuringArtists == null || !featuringArtists.Any())
        {
            return;
        }

        foreach (var featDto in featuringArtists)
        {
            // On récupère ou on crée l'artiste
            var featArtist = await GetArtist(featDto.Name) ?? await CreateArtist(featDto);

            // On crée le lien dans la table de jointure
            var joinEntity = new FeaturingArtistEntity
            {
                MusicId = musicId,
                ArtistId = featArtist.Id
            };

            // On sauvegarde le lien en base
            await _featuringRepo.Insert(joinEntity);
        }
    }


    public async Task<MusicDto?> GetById(int id)
    {
        var musicEntity = await _musicRepo.GetById(id);
        return musicEntity == null ? null : _mapper.Map<MusicDto>(musicEntity);
    }

    public async Task<MusicDto?> Insert(MusicDto music)
    {
        var musicEntity = _mapper.Map<MusicEntity>(music);
        var insertedEntity = await _musicRepo.Insert(musicEntity);
        return insertedEntity == null ? null : _mapper.Map<MusicDto>(insertedEntity);
    }

    public async Task<MusicDto?> GetByTitleAndAlbumAsync(string title, int albumId)
    {
        // On récupère l'entité depuis la base de données
        var musicEntity = await _musicRepo.GetByTitleAndAlbumAsync(title, albumId);

        // On la convertit en DTO pour l'envoyer au client, ou on retourne null
        return musicEntity == null ? null : _mapper.Map<MusicDto>(musicEntity);
    }
}
