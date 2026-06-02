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
                    FeaturingArtists = m.FeaturingArtists
                        .Select(a => new ArtistDto { Id = a.Id, Name = a.Name })
                        .ToList(),
                }).ToList(),
            });
        return mapper.Object;
    }

    [Fact]
    public async Task ListPageAsync_ReturnsAlbumsWithMusicCount()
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
        albumRepo
            .Setup(r => r.ListForCatalogPageAsync(It.IsAny<AlbumCatalogQuery>()))
            .ReturnsAsync(new PagedResult<AlbumEntity>
            {
                Items = albums,
                TotalCount = 1,
                Page = 1,
                PageSize = 24,
            });

        var sut = new AlbumService(albumRepo.Object, CreateMapper());

        var page = await sut.ListPageAsync(new AlbumCatalogQuery());

        page.Items.Should().HaveCount(1);
        page.Items[0].MusicCount.Should().Be(1);
        page.Items[0].Artist.Name.Should().Be("Nova");
        page.TotalCount.Should().Be(1);
    }

    [Fact]
    public async Task UpdateAsync_ChangesTitleAndYear()
    {
        var artist = new ArtistEntity { Id = 1, Name = "Nova" };
        var updated = new AlbumEntity
        {
            Id = 10,
            Title = "New Title",
            ArtistId = 1,
            Artist = artist,
            CoverImageUrl = "",
            ReleaseYear = 2025,
            Musics = [],
        };

        var albumRepo = new Mock<IAlbumRepository<AlbumEntity>>();
        albumRepo
            .Setup(r => r.UpdateCatalogAsync(10, "New Title", "Nova", "", 2025))
            .ReturnsAsync(updated);

        var sut = new AlbumService(albumRepo.Object, CreateMapper());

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
        var albumRepo = new Mock<IAlbumRepository<AlbumEntity>>();
        albumRepo
            .Setup(r => r.UpdateCatalogAsync(10, "Taken", "Nova", "", null))
            .ThrowsAsync(new InvalidOperationException("Conflict"));

        var sut = new AlbumService(albumRepo.Object, CreateMapper());

        var act = () => sut.UpdateAsync(10, new AlbumUpdateRequest
        {
            Title = "Taken",
            MainArtist = new ArtistNameRequest { Name = "Nova" },
        });

        await act.Should().ThrowAsync<InvalidOperationException>();
    }

    [Fact]
    public async Task UpdateAsync_DelegatesToRepositoryUpdateCatalog()
    {
        var artist = new ArtistEntity { Id = 2, Name = "Lyra" };
        var updated = new AlbumEntity
        {
            Id = 10,
            Title = "LP",
            ArtistId = 2,
            Artist = artist,
            Musics = [],
        };

        var albumRepo = new Mock<IAlbumRepository<AlbumEntity>>();
        albumRepo
            .Setup(r => r.UpdateCatalogAsync(10, "LP", "Lyra", "", null))
            .ReturnsAsync(updated);

        var sut = new AlbumService(albumRepo.Object, CreateMapper());

        var result = await sut.UpdateAsync(10, new AlbumUpdateRequest
        {
            Title = "LP",
            MainArtist = new ArtistNameRequest { Name = "Lyra" },
        });

        result!.Artist.Name.Should().Be("Lyra");
        albumRepo.Verify(
            r => r.UpdateCatalogAsync(10, "LP", "Lyra", "", null),
            Times.Once);
    }

    [Fact]
    public async Task DeleteAsync_DelegatesToRepository()
    {
        var albumRepo = new Mock<IAlbumRepository<AlbumEntity>>();
        albumRepo.Setup(r => r.DeleteAsync(10)).ReturnsAsync(true);

        var sut = new AlbumService(albumRepo.Object, CreateMapper());

        (await sut.DeleteAsync(10)).Should().BeTrue();
        albumRepo.Verify(r => r.DeleteAsync(10), Times.Once);
    }
}
