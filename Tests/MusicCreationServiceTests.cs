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
                ReleaseYear = album.ReleaseYear,
            },
            FeaturingArtists = e.FeaturingArtists.Select(a => new ArtistDto { Id = a.Id, Name = a.Name }).ToList(),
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
                MainArtist = new ArtistNameRequest { Name = mainArtistName },
            },
            Fingerprints = new List<FingerprintCreateItem>
            {
                new() { Token = 42L, AnchorTime = 10 },
            },
        };

    private static MusicEntity HydratedMusic(MusicEntity m, AlbumEntity album, List<ArtistEntity>? featuring = null)
    {
        m.Album = album;
        m.Album.Artist ??= new ArtistEntity { Id = album.ArtistId, Name = "ignored-in-map" };
        m.FeaturingArtists = featuring ?? [];
        return m;
    }

    [Fact]
    public async Task CreateAsync_DelegatesToRepositoryCreateCatalog()
    {
        var artist = new ArtistEntity { Id = 7, Name = "Nova" };
        var album = new AlbumEntity
        {
            Id = 20,
            Title = "Echoes",
            ArtistId = artist.Id,
            Artist = artist,
            CoverImageUrl = "",
            ReleaseYear = 2024,
        };
        var music = HydratedMusic(
            new MusicEntity { Id = 100, Title = "Track A", Duration = 120, AlbumId = 20 },
            album);

        var musicRepo = new Mock<IMusicPersistenceRepository<MusicEntity>>();
        musicRepo
            .Setup(m => m.CreateCatalogAsync(It.IsAny<MusicCatalogCreate>()))
            .ReturnsAsync(music);

        var sut = new MusicCreationService(musicRepo.Object, CreateMapper());

        var dto = await sut.CreateAsync(BaseRequest("Track A", "Echoes", "Nova"));

        dto.Should().NotBeNull();
        dto!.Album.Id.Should().Be(20);
        dto.Title.Should().Be("Track A");
        musicRepo.Verify(
            m => m.CreateCatalogAsync(
                It.Is<MusicCatalogCreate>(c =>
                    c.Title == "Track A"
                    && c.AlbumTitle == "Echoes"
                    && c.MainArtistName == "Nova"
                    && c.Fingerprints.Count == 1)),
            Times.Once);
    }

    [Fact]
    public async Task CreateAsync_WhenRepositoryThrows_Propagates()
    {
        var musicRepo = new Mock<IMusicPersistenceRepository<MusicEntity>>();
        musicRepo
            .Setup(m => m.CreateCatalogAsync(It.IsAny<MusicCatalogCreate>()))
            .ThrowsAsync(new InvalidOperationException("duplicate"));

        var sut = new MusicCreationService(musicRepo.Object, CreateMapper());

        var act = () => sut.CreateAsync(BaseRequest("Same", "LP", "A"));

        await act.Should().ThrowAsync<InvalidOperationException>();
    }
}
