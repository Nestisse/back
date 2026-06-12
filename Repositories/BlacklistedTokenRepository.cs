using Entities;
using Microsoft.EntityFrameworkCore;
using Shared;

namespace Repositories;

public sealed class BlacklistedTokenRepository(AppDB context) : IBlacklistedTokenRepository
{
    public async Task<int> DetectNewBlacklistedTokensAsync(
        int minDistinctMusicCount,
        CancellationToken cancellationToken = default)
    {
        if (minDistinctMusicCount <= 0)
        {
            return 0;
        }

        return await context.Database.ExecuteSqlRawAsync(
            """
            INSERT INTO "BlacklistedTokens" ("Token", "DetectedAt", "MusicCount")
            SELECT f."Token", NOW(), COUNT(DISTINCT f."MusicId")::integer
            FROM "Fingerprints" f
            LEFT JOIN "BlacklistedTokens" b ON b."Token" = f."Token"
            WHERE b."Token" IS NULL
            GROUP BY f."Token"
            HAVING COUNT(DISTINCT f."MusicId") >= {0}
            ON CONFLICT ("Token") DO NOTHING
            """,
            minDistinctMusicCount,
            cancellationToken);
    }
}
