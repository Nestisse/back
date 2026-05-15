using AutoMapper;
using Dto.Music;
using Dto.Music.Requests;
using Entities;
using FluentAssertions;
using Moq;
using Services;
using Shared;

namespace Tests;

public class MusicCreationServiceTests
{
    private static MusicDto ToMusicDto(MusicEntity e)
    {
        var album = e.Album ?? throw new InvalidOperationException("Album required for mapping");
        var ar = album.Artist ?? throw new InvalidOperationException("Artist required");
        return new MusicDto
        {
            Id = e.Id,
            Title = e.Title,
            Duration = e.Duration,
            Album = new AlbumDto
            {
                Id = album.Id,
                Title = album.Title,
                Artist = new ArtistDto { Id = ar.Id, Name = ar.Name },
                CoverImageUrl = string.IsNullOrEmpty(album.CoverImageUrl) ? null : album.CoverImageUrl,
                ReleaseYear = album.ReleaseYear
            },
            FeaturingArtists = e.FeaturingArtists.Select(a => new ArtistDto { Id = a.Id, Name = a.Name }).ToList()
        };
    }

    private static IMapper CreateMapper()
    {
        var mapper = new Mock<IMapper>();
        mapper.Setup(x => x.Map<MusicDto>(It.IsAny<MusicEntity>()))
            .Returns((MusicEntity e) => ToMusicDto(e));
        return mapper.Object;
    }

    private static MusicCreateRequest BaseRequest(string musicTitle, string albumTitle, string mainArtistName) =>
        new()
        {
            Title = musicTitle,
            Duration = 120,
            Album = new AlbumCreateRequest
            {
                Title = albumTitle,
                MainArtist = new ArtistNameRequest { Name = mainArtistName }
            },
            Fingerprints = new List<FingerprintCreateItem>
            {
                new() { Token = 42L, AnchorTime = 10 }
            }
        };

    private static MusicEntity HydratedMusic(MusicEntity m, AlbumEntity album, List<ArtistEntity>? featuring = null)
    {
        m.Album = album;
        m.Album.Artist ??= new ArtistEntity { Id = album.ArtistId, Name = "ignored-in-map" };
        m.FeaturingArtists = featuring ?? [];
        return m;
    }

    [Fact]
    public async Task CreateAsync_AddsTrack_ToExistingAlbum_WhenArtistAndAlbumAlreadyExist()
    {
        var artist = new ArtistEntity { Id = 7, Name = "Nova" };
        var album = new AlbumEntity
        {
            Id = 20,
            Title = "Echoes",
            ArtistId = artist.Id,
            Artist = artist,
            CoverImageUrl = "",
            ReleaseYear = 2024
        };

        var artistRepo = new Mock<IArtistRepository<ArtistEntity>>();
        artistRepo.Setup(a => a.GetByNameAsync("Nova")).ReturnsAsync(artist);
        artistRepo.Setup(a => a.Insert(It.IsAny<ArtistEntity>())).ThrowsAsync(new InvalidOperationException("artist insert should not run"));

        var albumRepo = new Mock<IAlbumRepository<AlbumEntity>>();
        albumRepo.Setup(a => a.GetByTitleAndArtistAsync("Echoes", 7)).ReturnsAsync(album);
        albumRepo.Setup(a => a.Insert(It.IsAny<AlbumEntity>())).ThrowsAsync(new InvalidOperationException("album insert should not run"));

        MusicEntity? insertedMusic = null;
        var musicRepo = new Mock<IMusicPersistenceRepository<MusicEntity>>();
        musicRepo.Setup(m => m.GetByTitleAndAlbumAsync("Track A", 20)).ReturnsAsync((MusicEntity?)null);
        musicRepo.Setup(m => m.Insert(It.IsAny<MusicEntity>())).ReturnsAsync((MusicEntity x) =>
        {
            insertedMusic = x;
            x.Id = 100;
            return x;
        });
        musicRepo.Setup(m => m.GetById(100)).Returns(() =>
            Task.FromResult<MusicEntity?>(HydratedMusic(insertedMusic!, album)));

        List<FingerprintEntity>? batch = null;
        var fpRepo = new Mock<IFingerprintsRepository<FingerprintEntity>>();
        fpRepo.Setup(f => f.InsertBatch(It.IsAny<List<FingerprintEntity>>()))
            .Callback<List<FingerprintEntity>>(l => batch = l)
            .Returns(Task.CompletedTask);

        var sut = new MusicCreationService(musicRepo.Object, artistRepo.Object, albumRepo.Object, fpRepo.Object, CreateMapper());

        var dto = await sut.CreateAsync(BaseRequest("Track A", "Echoes", "Nova"));

        dto.Should().NotBeNull();
        dto!.Album.Id.Should().Be(20);
        dto.Title.Should().Be("Track A");
        insertedMusic!.AlbumId.Should().Be(20);
        batch.Should().HaveCount(1);
        batch![0].MusicId.Should().Be(100);
        batch[0].Token.Should().Be(42L);
        artistRepo.Verify(a => a.Insert(It.IsAny<ArtistEntity>()), Times.Never);
        albumRepo.Verify(a => a.Insert(It.IsAny<AlbumEntity>()), Times.Never);
    }

    [Fact]
    public async Task CreateAsync_CreatesArtist_Album_AndTrack_WhenNeitherExists()
    {
        var artistRepo = new Mock<IArtistRepository<ArtistEntity>>();
        artistRepo.Setup(a => a.GetByNameAsync("Lyra")).ReturnsAsync((ArtistEntity?)null);
        artistRepo.Setup(a => a.Insert(It.Is<ArtistEntity>(e => e.Name == "Lyra")))
            .ReturnsAsync((ArtistEntity e) =>
            {
                e.Id = 1;
                return e;
            });

        var albumRepo = new Mock<IAlbumRepository<AlbumEntity>>();
        albumRepo.Setup(a => a.GetByTitleAndArtistAsync("Debut", 1)).ReturnsAsync((AlbumEntity?)null);
        AlbumEntity? createdAlbum = null;
        albumRepo.Setup(a => a.Insert(It.IsAny<AlbumEntity>())).ReturnsAsync((AlbumEntity al) =>
        {
            createdAlbum = al;
            al.Id = 50;
            return al;
        });

        MusicEntity? insertedMusic = null;
        var musicRepo = new Mock<IMusicPersistenceRepository<MusicEntity>>();
        musicRepo.Setup(m => m.GetByTitleAndAlbumAsync("First Song", 50)).ReturnsAsync((MusicEntity?)null);
        musicRepo.Setup(m => m.Insert(It.IsAny<MusicEntity>())).ReturnsAsync((MusicEntity x) =>
        {
            insertedMusic = x;
            x.Id = 200;
            return x;
        });

        var resolvedArtist = new ArtistEntity { Id = 1, Name = "Lyra" };
        musicRepo.Setup(m => m.GetById(200)).Returns(() =>
            Task.FromResult<MusicEntity?>(HydratedMusic(insertedMusic!, new AlbumEntity
            {
                Id = 50,
                Title = "Debut",
                ArtistId = 1,
                Artist = resolvedArtist,
                CoverImageUrl = "",
                ReleaseYear = DateTime.UtcNow.Year
            })));

        var fpRepo = new Mock<IFingerprintsRepository<FingerprintEntity>>();
        fpRepo.Setup(f => f.InsertBatch(It.IsAny<List<FingerprintEntity>>())).Returns(Task.CompletedTask);

        var sut = new MusicCreationService(musicRepo.Object, artistRepo.Object, albumRepo.Object, fpRepo.Object, CreateMapper());

        var dto = await sut.CreateAsync(BaseRequest("First Song", "Debut", "Lyra"));

        dto.Should().NotBeNull();
        artistRepo.Verify(a => a.Insert(It.IsAny<ArtistEntity>()), Times.Once);
        albumRepo.Verify(a => a.Insert(It.IsAny<AlbumEntity>()), Times.Once);
        insertedMusic!.AlbumId.Should().Be(50);
        createdAlbum!.ArtistId.Should().Be(1);
    }

    [Fact]
    public async Task CreateAsync_CreatesAlbumOnly_WhenArtistExistsButAlbumDoesNot()
    {
        var artist = new ArtistEntity { Id = 3, Name = "Orion" };

        var artistRepo = new Mock<IArtistRepository<ArtistEntity>>();
        artistRepo.Setup(a => a.GetByNameAsync("Orion")).ReturnsAsync(artist);

        var albumRepo = new Mock<IAlbumRepository<AlbumEntity>>();
        albumRepo.Setup(a => a.GetByTitleAndArtistAsync("Side Project", 3)).ReturnsAsync((AlbumEntity?)null);
        AlbumEntity? createdAlbum = null;
        albumRepo.Setup(a => a.Insert(It.IsAny<AlbumEntity>())).ReturnsAsync((AlbumEntity al) =>
        {
            createdAlbum = al;
            al.Id = 60;
            return al;
        });

        MusicEntity? insertedMusic = null;
        var musicRepo = new Mock<IMusicPersistenceRepository<MusicEntity>>();
        musicRepo.Setup(m => m.GetByTitleAndAlbumAsync("Bonus", 60)).ReturnsAsync((MusicEntity?)null);
        musicRepo.Setup(m => m.Insert(It.IsAny<MusicEntity>())).ReturnsAsync((MusicEntity x) =>
        {
            insertedMusic = x;
            x.Id = 300;
            return x;
        });
        musicRepo.Setup(m => m.GetById(300)).Returns(() =>
            Task.FromResult<MusicEntity?>(HydratedMusic(insertedMusic!, new AlbumEntity
            {
                Id = 60,
                Title = "Side Project",
                ArtistId = 3,
                Artist = artist,
                CoverImageUrl = "",
                ReleaseYear = 2025
            })));

        var fpRepo = new Mock<IFingerprintsRepository<FingerprintEntity>>();
        fpRepo.Setup(f => f.InsertBatch(It.IsAny<List<FingerprintEntity>>())).Returns(Task.CompletedTask);

        var sut = new MusicCreationService(musicRepo.Object, artistRepo.Object, albumRepo.Object, fpRepo.Object, CreateMapper());

        var dto = await sut.CreateAsync(BaseRequest("Bonus", "Side Project", "Orion"));

        dto.Should().NotBeNull();
        artistRepo.Verify(a => a.Insert(It.IsAny<ArtistEntity>()), Times.Never);
        albumRepo.Verify(a => a.Insert(It.IsAny<AlbumEntity>()), Times.Once);
        createdAlbum!.ArtistId.Should().Be(3);
        insertedMusic!.AlbumId.Should().Be(60);
    }

    [Fact]
    public async Task CreateAsync_WhenSameTrackTitleOnSameAlbum_DoesNotInsertFingerprintsAgain()
    {
        var artist = new ArtistEntity { Id = 1, Name = "A" };
        var album = new AlbumEntity { Id = 2, Title = "LP", ArtistId = 1, Artist = artist, CoverImageUrl = "", ReleaseYear = 2020 };
        var existingMusic = new MusicEntity { Id = 99, Title = "Same", Duration = 60, AlbumId = 2, Album = album };

        var artistRepo = new Mock<IArtistRepository<ArtistEntity>>();
        artistRepo.Setup(a => a.GetByNameAsync("A")).ReturnsAsync(artist);

        var albumRepo = new Mock<IAlbumRepository<AlbumEntity>>();
        albumRepo.Setup(a => a.GetByTitleAndArtistAsync("LP", 1)).ReturnsAsync(album);

        var musicRepo = new Mock<IMusicPersistenceRepository<MusicEntity>>();
        musicRepo.Setup(m => m.GetByTitleAndAlbumAsync("Same", 2)).ReturnsAsync(existingMusic);
        musicRepo.Setup(m => m.GetById(99)).ReturnsAsync(existingMusic);

        var fpRepo = new Mock<IFingerprintsRepository<FingerprintEntity>>();

        var sut = new MusicCreationService(musicRepo.Object, artistRepo.Object, albumRepo.Object, fpRepo.Object, CreateMapper());

        var dto = await sut.CreateAsync(BaseRequest("Same", "LP", "A"));

        dto!.Id.Should().Be(99);
        fpRepo.Verify(f => f.InsertBatch(It.IsAny<List<FingerprintEntity>>()), Times.Never);
        musicRepo.Verify(m => m.Insert(It.IsAny<MusicEntity>()), Times.Never);
    }
}
