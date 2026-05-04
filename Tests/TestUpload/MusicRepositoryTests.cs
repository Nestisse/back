using Xunit;
using Microsoft.EntityFrameworkCore;
using Entities;
using Repositories;
using System.Threading.Tasks;

namespace Tests.TestUpload
{
    public class MusicRepositoryTests
    {
        [Fact]
        public async Task Insert_ShouldAddMusicToDatabase()
        {
            // --- ARRANGE ---
            var options = new DbContextOptionsBuilder<AppDB>()
                .UseInMemoryDatabase(databaseName: "TestDB_Music")
                .Options;

            using (var context = new AppDB(options))
            {
                var repository = new MusicRepository(context);

                var newMusic = new MusicEntity
                {
                    Title = "Ciel",
                    AlbumId = 1, // ID d'album fictif
                    Duration = 180.0f
                };

                // --- ACT ---
                await repository.Insert(newMusic);
            }

            // --- ASSERT ---
            using (var context = new AppDB(options))
            {
                var musicCount = await context.Musics.CountAsync();
                var savedMusic = await context.Musics.FirstAsync();

                Assert.Equal(1, musicCount);
                Assert.Equal("Ciel", savedMusic.Title);
            }
        }
    }

}
