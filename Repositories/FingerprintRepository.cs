using Shared;
using Entities;
using Microsoft.EntityFrameworkCore;

namespace Repositories;

public class FingerprintRepository(AppDB context)
    : GenericRepository<FingerprintEntity>(context), IFingerprintsRepository<FingerprintEntity>
{
    public async Task<List<FingerprintEntity>> GetMatches(long[] hashes)
    {
        if (hashes.Length == 0)
        {
            return [];
        }

        return await Set
            .AsNoTracking()
            .Where(f => hashes.Contains(f.Token))
            .ToListAsync();
    }

    public async Task InsertBatch(List<FingerprintEntity> fingerprints)
    {
        await Set.AddRangeAsync(fingerprints);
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
