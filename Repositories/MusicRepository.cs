using Shared;
using Entities;
using Microsoft.EntityFrameworkCore;
namespace Repositories;

public class MusicRepository : GenericRepository<MusicEntity>, IMusicRepository<MusicEntity>
{
    public MusicRepository(AppDB context) : base(context) { }

    public async Task<MusicEntity> GetById(int id)
    {
        var result = await this.Set.FindAsync(id);

        if (result == null)
        {
            throw new Exception("Music not found");
        }
        return result;
    }

    public async Task<MusicEntity?> GetByTitleAndAlbumAsync(string title, int albumId)
    {
        // Cherche la musique qui a le même titre dans le même album
        return await Set.FirstOrDefaultAsync(m => m.Title == title && m.AlbumId == albumId);
    }


    public async Task<MusicEntity?> Insert(MusicEntity music)
    {
        var entity =  await this.Set.AddAsync(music);
        await Context.SaveChangesAsync();
        return entity.Entity;
    }
}
