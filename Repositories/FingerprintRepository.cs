using Shared;
using Entities;
using Microsoft.EntityFrameworkCore;

namespace Repositories;

public class FingerprintRepository : GenericRepository<FingerprintEntity>, IFingerprintsRepository<FingerprintEntity>
{
    public FingerprintRepository(AppDB context) : base(context) { }
    public async Task<List<FingerprintEntity>> GetMatches(List<long> hashes)
    {
       return await this.Set
                        .AsNoTracking() 
                        .Where(f => hashes.Contains(f.Token))
                        .ToListAsync();
    }
    public async Task InsertBatch(List<FingerprintEntity> fingerprints)
    {
        await this.Set.AddRangeAsync(fingerprints);
        await Context.SaveChangesAsync();
    }

    public async Task<bool> HasForMusicAsync(int musicId)
    {
        return await Set.AnyAsync(f => f.MusicId == musicId);
    }

    public async Task DeleteForMusicAsync(int musicId)
    {
        await Set.Where(f => f.MusicId == musicId).ExecuteDeleteAsync();
    }
}
