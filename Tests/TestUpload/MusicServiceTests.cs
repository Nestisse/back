using Dto;
using Entities;
using Moq;
using Repositories;
using Services;
using Shared;
using System.Collections.Generic;
using System.Threading.Tasks;
using Xunit;
using AutoMapper;

namespace Tests.TestUpload
{
    public class MusicServiceTests
    {
        // -------------------------------------------------------------------
        // TEST 1 : Cas où la musique n'existe pas en base
        // -------------------------------------------------------------------
        [Fact]
        public async Task AddMusicWithFingerprintsAsync_ShouldMapAndInsertEverything_WhenMusicIsNew()
        {
            // --- ARRANGE ---
            var mockArtistRepo = new Mock<IArtistRepository>();
            var mockAlbumRepo = new Mock<IAlbumRepository>();
            var mockMusicRepo = new Mock<IMusicRepository<MusicEntity>>();
            var mockFingerprintRepo = new Mock<IFingerprintsRepository<FingerprintEntity>>();
            var mockFeatRepo = new Mock<IFeaturingArtistRepository>();
            var mockMapper = new Mock<IMapper>();

            mockArtistRepo.Setup(r => r.GetByNameAsync("Daft Punk")).ReturnsAsync((ArtistEntity)null);
            mockArtistRepo.Setup(r => r.Insert(It.IsAny<ArtistEntity>()))
                          .ReturnsAsync(new ArtistEntity { Id = 1, Name = "Daft Punk" });

            mockArtistRepo.Setup(r => r.GetByNameAsync("Pharrell Williams"))
                          .ReturnsAsync(new ArtistEntity { Id = 2, Name = "Pharrell Williams" });

            mockAlbumRepo.Setup(r => r.GetByTitleAndArtistAsync(It.IsAny<string>(), It.IsAny<int>())).ReturnsAsync((AlbumEntity)null);
            mockAlbumRepo.Setup(r => r.Insert(It.IsAny<AlbumEntity>()))
                         .ReturnsAsync(new AlbumEntity { Id = 1, Title = "Random Access Memories", Year = 2013, Type = AlbumType.Album });

            mockMusicRepo.Setup(r => r.GetByTitleAndAlbumAsync("Get Lucky", 1)).ReturnsAsync((MusicEntity)null);

            mockMusicRepo.Setup(r => r.Insert(It.IsAny<MusicEntity>()))
                         .ReturnsAsync((MusicEntity m) => { m.Id = 99; return m; });

            mockMapper.Setup(m => m.Map<MusicDto>(It.IsAny<MusicEntity>()))
                .Returns((MusicEntity source) => new MusicDto
                {
                    Id = source.Id,
                    Title = source.Title
                    // Assigne les autres propriétés nécessaires pour ton test
                });

            var musicService = new MusicService(
                mockArtistRepo.Object, mockAlbumRepo.Object, mockMusicRepo.Object, mockFingerprintRepo.Object, mockFeatRepo.Object, mockMapper.Object
            );

            var request = CreateValidMockRequest();

            // --- ACT ---
            var result = await musicService.AddMusicWithFingerprintsAsync(request);

            // --- ASSERT ---
            Assert.NotNull(result);
            Assert.Equal(99, result.Id);
            mockFeatRepo.Verify(r => r.Insert(It.IsAny<FeaturingArtistEntity>()), Times.Once);
            mockFingerprintRepo.Verify(r => r.AddRangeAsync(It.IsAny<List<FingerprintEntity>>()), Times.Once);
        }

        // -------------------------------------------------------------------
        // TEST 2 : Cas où la musique existe déjà
        // -------------------------------------------------------------------
        [Fact]
        public async Task AddMusicWithFingerprintsAsync_ShouldReturnExisting_AndNotDuplicate_WhenMusicAlreadyExists()
        {
            // --- ARRANGE ---
            var mockArtistRepo = new Mock<IArtistRepository>();
            var mockAlbumRepo = new Mock<IAlbumRepository>();
            var mockMusicRepo = new Mock<IMusicRepository<MusicEntity>>();
            var mockFingerprintRepo = new Mock<IFingerprintsRepository<FingerprintEntity>>();
            var mockFeatRepo = new Mock<IFeaturingArtistRepository>();
            var mockMapper = new Mock<IMapper>();

            // On simule que l'artiste, l'album et la musique existent déjà
            mockArtistRepo.Setup(r => r.GetByNameAsync("Daft Punk"))
                          .ReturnsAsync(new ArtistEntity { Id = 1, Name = "Daft Punk" });

            mockAlbumRepo.Setup(r => r.GetByTitleAndArtistAsync("Random Access Memories", 1))
                         .ReturnsAsync(new AlbumEntity { Id = 1, Title = "Random Access Memories", ArtistId = 1 });

            var existingMusic = new MusicEntity { Id = 50, Title = "Get Lucky", AlbumId = 1 };
            mockMusicRepo.Setup(r => r.GetByTitleAndAlbumAsync("Get Lucky", 1)).ReturnsAsync(existingMusic);

            mockMapper.Setup(m => m.Map<MusicDto>(It.IsAny<MusicEntity>()))
                .Returns((MusicEntity source) => new MusicDto
                {
                    Id = source.Id,
                    Title = source.Title
                    // Assigne les autres propriétés nécessaires pour ton test
                });

            var musicService = new MusicService(
                mockArtistRepo.Object, mockAlbumRepo.Object, mockMusicRepo.Object, mockFingerprintRepo.Object, mockFeatRepo.Object, mockMapper.Object
            );

            var request = CreateValidMockRequest();

            // --- ACT ---
            var result = await musicService.AddMusicWithFingerprintsAsync(request);

            // --- ASSERT ---
            Assert.NotNull(result);
            Assert.Equal(50, result.Id);

            mockMusicRepo.Verify(r => r.Insert(It.IsAny<MusicEntity>()), Times.Never); // La musique n'est pas recréée
            mockFeatRepo.Verify(r => r.Insert(It.IsAny<FeaturingArtistEntity>()), Times.Never); // Les featurings sont ignorés
            mockFingerprintRepo.Verify(r => r.AddRangeAsync(It.IsAny<List<FingerprintEntity>>()), Times.Never); // Les empreintes sont ignorées
        }

        // -------------------------------------------------------------------
        // MÉTHODE UTILITAIRE
        // -------------------------------------------------------------------
        private MusicUploadDto CreateValidMockRequest()
        {
            return new MusicUploadDto
            {
                Music = new MusicDto
                {
                    Title = "Get Lucky",
                    FeaturingArtists = new List<ArtistDto> { new ArtistDto { Name = "Pharrell Williams" } },
                    Album = new AlbumDto
                    {
                        MainArtist = new ArtistDto { Name = "Daft Punk" },
                        Title = "Random Access Memories",
                        Year = 2013,
                        Type = AlbumType.Album,
                        CoverPath = "ram_cover.jpg"
                    }
                },
                Fingerprints = new List<FingerprintDto>
                {
                    new FingerprintDto { Token = 123456u, AnchorTime = 10 }
                }
            };
        }
    }

}
