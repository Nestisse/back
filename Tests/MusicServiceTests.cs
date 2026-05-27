using AutoMapper;
using Entities;
using FluentAssertions;
using Moq;
using Services;
using Shared;

namespace Tests;

public class MusicServiceTests
{
    [Fact]
    public async Task DeleteAsync_WhenMusicExists_DeletesAndReturnsTrue()
    {
        var music = new MusicEntity { Id = 5, Title = "Track", Duration = 60, AlbumId = 1 };
        var repo = new Mock<IMusicPersistenceRepository<MusicEntity>>();
        repo.Setup(r => r.GetById(5)).ReturnsAsync(music);
        repo.Setup(r => r.DeleteAsync(5)).Returns(Task.CompletedTask);

        var sut = new MusicService(repo.Object, Mock.Of<IMapper>());

        var deleted = await sut.DeleteAsync(5);

        deleted.Should().BeTrue();
        repo.Verify(r => r.DeleteAsync(5), Times.Once);
    }

    [Fact]
    public async Task DeleteAsync_WhenMusicMissing_ReturnsFalse()
    {
        var repo = new Mock<IMusicPersistenceRepository<MusicEntity>>();
        repo.Setup(r => r.GetById(5)).ReturnsAsync((MusicEntity?)null);

        var sut = new MusicService(repo.Object, Mock.Of<IMapper>());

        var deleted = await sut.DeleteAsync(5);

        deleted.Should().BeFalse();
        repo.Verify(r => r.DeleteAsync(It.IsAny<int>()), Times.Never);
    }
}
