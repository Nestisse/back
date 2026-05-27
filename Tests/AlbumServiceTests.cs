using AutoMapper;
using Dto.Music;
using Dto.Music.Requests;
using Entities;
using FluentAssertions;
using Moq;
using Services;
using Shared;

namespace Tests;

public class AlbumServiceTests
{
    private static IMapper CreateMapper()
    {
        var mapper = new Mock<IMapper>();
        mapper.Setup(m => m.Map<AlbumWithMusicsDto>(It.IsAny<AlbumEntity>()))
            .Returns((AlbumEntity e) => new AlbumWithMusicsDto
            {
                Id = e.Id,
                Title = e.Title,
                ReleaseYear = e.ReleaseYear,
                CoverImageUrl = string.IsNullOrEmpty(e.CoverImageUrl) ? null : e.CoverImageUrl,
                Artist = new ArtistDto
                {
                    Id = e.Artist?.Id ?? e.ArtistId,
                    Name = e.Artist?.Name ?? "Unknown",
                },
                Musics = e.Musics.Select(m => new MusicSummaryDto
                {
                    Id = m.Id,
                    Title = m.Title,
                    Duration = m.Duration,
                }).ToList(),
            });
        return mapper.Object;
    }

    [Fact]
    public async Task ListAsync_ReturnsAlbumsWithMusicCount()
    {
        var artist = new ArtistEntity { Id = 1, Name = "Nova" };
        var albums = new List<AlbumEntity>
        {
            new()
            {
                Id = 10,
                Title = "Echoes",
                ArtistId = 1,
                Artist = artist,
                CoverImageUrl = "https://example.com/cover.jpg",
                ReleaseYear = 2024,
                Musics = [new MusicEntity { Id = 1, Title = "A", Duration = 120, AlbumId = 10 }],
            },
        };

        var albumRepo = new Mock<IAlbumRepository<AlbumEntity>>();
        albumRepo.Setup(r => r.ListForCatalogAsync()).ReturnsAsync(albums);

        var sut = new AlbumService(albumRepo.Object, Mock.Of<IArtistRepository<ArtistEntity>>(), CreateMapper());

        var list = await sut.ListAsync();

        list.Should().HaveCount(1);
        list[0].MusicCount.Should().Be(1);
        list[0].Artist.Name.Should().Be("Nova");
    }

    [Fact]
    public async Task UpdateAsync_ChangesTitleAndYear()
    {
        var artist = new ArtistEntity { Id = 1, Name = "Nova" };
        var album = new AlbumEntity
        {
            Id = 10,
            Title = "Old",
            ArtistId = 1,
            Artist = artist,
            CoverImageUrl = "",
            ReleaseYear = 2020,
            Musics = [],
        };

        var albumRepo = new Mock<IAlbumRepository<AlbumEntity>>();
        albumRepo.Setup(r => r.GetByIdWithMusics(10)).ReturnsAsync(album);
        albumRepo.Setup(r => r.GetByTitleAndArtistAsync("New Title", 1)).ReturnsAsync((AlbumEntity?)null);
        albumRepo.Setup(r => r.UpdateAsync(It.IsAny<AlbumEntity>())).ReturnsAsync((AlbumEntity a) => a);

        var artistRepo = new Mock<IArtistRepository<ArtistEntity>>();
        artistRepo.Setup(a => a.GetByNameAsync("Nova")).ReturnsAsync(artist);

        var sut = new AlbumService(albumRepo.Object, artistRepo.Object, CreateMapper());

        var result = await sut.UpdateAsync(10, new AlbumUpdateRequest
        {
            Title = "New Title",
            MainArtist = new ArtistNameRequest { Name = "Nova" },
            ReleaseYear = 2025,
        });

        result.Should().NotBeNull();
        result!.Title.Should().Be("New Title");
        result.ReleaseYear.Should().Be(2025);
    }

    [Fact]
    public async Task UpdateAsync_WhenTitleArtistConflictOnOtherAlbum_Throws()
    {
        var artist = new ArtistEntity { Id = 1, Name = "Nova" };
        var album = new AlbumEntity { Id = 10, Title = "Mine", ArtistId = 1, Artist = artist, Musics = [] };
        var other = new AlbumEntity { Id = 99, Title = "Taken", ArtistId = 1 };

        var albumRepo = new Mock<IAlbumRepository<AlbumEntity>>();
        albumRepo.Setup(r => r.GetByIdWithMusics(10)).ReturnsAsync(album);
        albumRepo.Setup(r => r.GetByTitleAndArtistAsync("Taken", 1)).ReturnsAsync(other);

        var artistRepo = new Mock<IArtistRepository<ArtistEntity>>();
        artistRepo.Setup(a => a.GetByNameAsync("Nova")).ReturnsAsync(artist);

        var sut = new AlbumService(albumRepo.Object, artistRepo.Object, CreateMapper());

        var act = () => sut.UpdateAsync(10, new AlbumUpdateRequest
        {
            Title = "Taken",
            MainArtist = new ArtistNameRequest { Name = "Nova" },
        });

        await act.Should().ThrowAsync<InvalidOperationException>();
    }

    [Fact]
    public async Task UpdateAsync_CreatesArtistWhenRenamed()
    {
        var oldArtist = new ArtistEntity { Id = 1, Name = "Nova" };
        var newArtist = new ArtistEntity { Id = 2, Name = "Lyra" };
        var album = new AlbumEntity
        {
            Id = 10,
            Title = "LP",
            ArtistId = 1,
            Artist = oldArtist,
            Musics = [],
        };

        var albumRepo = new Mock<IAlbumRepository<AlbumEntity>>();
        albumRepo.Setup(r => r.GetByIdWithMusics(10)).ReturnsAsync(album);
        albumRepo.Setup(r => r.GetByTitleAndArtistAsync("LP", 2)).ReturnsAsync((AlbumEntity?)null);
        albumRepo.Setup(r => r.UpdateAsync(It.IsAny<AlbumEntity>())).ReturnsAsync((AlbumEntity a) => a);

        var artistRepo = new Mock<IArtistRepository<ArtistEntity>>();
        artistRepo.Setup(a => a.GetByNameAsync("Lyra")).ReturnsAsync((ArtistEntity?)null);
        artistRepo.Setup(a => a.Insert(It.Is<ArtistEntity>(e => e.Name == "Lyra"))).ReturnsAsync(newArtist);

        var sut = new AlbumService(albumRepo.Object, artistRepo.Object, CreateMapper());

        var result = await sut.UpdateAsync(10, new AlbumUpdateRequest
        {
            Title = "LP",
            MainArtist = new ArtistNameRequest { Name = "Lyra" },
        });

        result!.Artist.Name.Should().Be("Lyra");
        artistRepo.Verify(a => a.Insert(It.IsAny<ArtistEntity>()), Times.Once);
    }
}
