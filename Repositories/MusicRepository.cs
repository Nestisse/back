using Shared;
using Entities;
using Microsoft.EntityFrameworkCore;
namespace Repositories;

public class MusicRepository : GenericRepository<MusicEntity>, IMusicPersistenceRepository<MusicEntity>
{
    public MusicRepository(AppDB context) : base(context) { }

    public async Task<MusicEntity?> GetById(int id)
    {
       return await Set
           .Include(m => m.Album)
           .ThenInclude(a => a!.Artist)
           .Include(m => m.FeaturingArtists)
           .FirstOrDefaultAsync(m => m.Id == id);
    }

    public async Task<MusicEntity?> GetByTitleAndAlbumAsync(string title, int albumId)
    {
        return await Set
            .Include(m => m.Album)
            .ThenInclude(a => a!.Artist)
            .Include(m => m.FeaturingArtists)
            .FirstOrDefaultAsync(m => m.Title == title && m.AlbumId == albumId);
    }

    public async Task<MusicEntity?> Insert(MusicEntity music)
    {
        var entity =  await this.Set.AddAsync(music);
        await Context.SaveChangesAsync();
        return entity.Entity;
    }

    public async Task DeleteAsync(int id)
    {
        var entity = await Set.FindAsync(id);
        if (entity == null)
        {
            return;
        }

        await Context.Database.ExecuteSqlInterpolatedAsync(
            $"""DELETE FROM "Fingerprints" WHERE "MusicId" = {id}""");
        Set.Remove(entity);
        await Context.SaveChangesAsync();
    }
}
