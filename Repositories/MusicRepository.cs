using Shared;
using Entities;
namespace Repositories;

public class MusicRepository : GenericRepository<MusicEntity>, IMusicRepository<MusicEntity, MusicEntity>
{
    public MusicRepository(AppDB context) : base(context) { }

    public async Task<MusicEntity?> GetById(int id)
    {
       return await this.Set.FindAsync(id);
    }

    public async Task<MusicEntity?> Insert(MusicEntity music)
    {
        var entity =  await this.Set.AddAsync(music);
        await Context.SaveChangesAsync();
        return entity.Entity;
    }
}
