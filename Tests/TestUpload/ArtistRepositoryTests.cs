using Xunit;
using Microsoft.EntityFrameworkCore;
using Entities;
using Repositories;
using System.Threading.Tasks;

namespace Tests.TestUpload
{
    public class ArtistRepositoryTests
    {
        [Fact]
        public async Task Insert_ShouldAddArtistToDatabase()
        {
            // --- ARRANGE ---
            var options = new DbContextOptionsBuilder<AppDB>()
                .UseInMemoryDatabase(databaseName: "TestDB_Artist")
                .Options;

            using (var context = new AppDB(options))
            {
                var repository = new ArtistRepository(context);
                var newArtist = new ArtistEntity { Name = "Daft Punk" };

                // --- ACT ---
                await repository.Insert(newArtist);
            }

            // --- ASSERT ---
            using (var context = new AppDB(options))
            {
                var artistCount = await context.Artists.CountAsync();
                var savedArtist = await context.Artists.FirstAsync();

                Assert.Equal(1, artistCount);
                Assert.Equal("Daft Punk", savedArtist.Name);
            }
        }
    }

}
