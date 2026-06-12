using Shared;
using Entities;
using Microsoft.EntityFrameworkCore;

namespace Repositories;

public class FingerprintRepository(AppDB appDb)
    : GenericRepository<FingerprintEntity>(appDb), IFingerprintsRepository<FingerprintEntity>
{
    public async Task<List<FingerprintEntity>> GetMatches(long[] hashes)
    {
        if (hashes.Length == 0)
        {
            return [];
        }

        return await appDb.FingerprintMatchIndex
            .AsNoTracking()
            .Where(f => hashes.Contains(f.Token))
            .Select(f => new FingerprintEntity
            {
                MusicId = f.MusicId,
                Token = f.Token,
                AnchorTime = f.AnchorTime,
            })
            .ToListAsync();
    }

    public async Task InsertBatch(List<FingerprintEntity> fingerprints)
    {
        await Set.AddRangeAsync(fingerprints);
        await appDb.SaveChangesAsync();
    }

    public async Task<bool> HasForMusicAsync(int musicId)
    {
        return await Set.AnyAsync(f => f.MusicId == musicId);
    }
}
