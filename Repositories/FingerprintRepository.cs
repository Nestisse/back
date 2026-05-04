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

    public async Task AddRangeAsync(List<FingerprintEntity> fingerprints)
    {
        await Context.AddRangeAsync(fingerprints);
        await Context.SaveChangesAsync();
    }

}
