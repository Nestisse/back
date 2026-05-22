namespace Shared;

public interface IFingerprintsRepository<TEntity> where TEntity : class
{
    Task<List<TEntity>> GetMatches(List<long> hashes);

    Task InsertBatch(List<TEntity> fingerprints);

    Task<bool> HasForMusicAsync(int musicId);

    Task DeleteForMusicAsync(int musicId);
}
