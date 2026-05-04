using Xunit;
using Microsoft.EntityFrameworkCore;
using Entities;
using Repositories;
using System.Threading.Tasks;

namespace Tests.TestUpload
{
    public class AlbumRepositoryTests
    {
        [Fact]
        public async Task Insert_ShouldAddAlbumToDatabase()
        {
            // --- ARRANGE ---
            var options = new DbContextOptionsBuilder<AppDB>()
                .UseInMemoryDatabase(databaseName: "TestDB_Album")
                .Options;

            using (var context = new AppDB(options))
            {
                var repository = new AlbumRepository(context);
                var newAlbum = new AlbumEntity { Title = "Utopia", Year = 2023, Type = AlbumType.Album };

                // --- ACT ---
                await repository.Insert(newAlbum);
            }

            // --- ASSERT ---
            using (var context = new AppDB(options))
            {
                var albumCount = await context.Albums.CountAsync();
                var savedAlbum = await context.Albums.FirstAsync();

                Assert.Equal(1, albumCount);
                Assert.Equal("Utopia", savedAlbum.Title);
            }
        }
    }

}
