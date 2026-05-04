using Entities;

namespace Shared;

public interface IFingerprintsRepository<TEntity> where TEntity : class
{
    Task<List<TEntity>> GetMatches(List<long> hashes);

    Task InsertBatch(List<TEntity> fingerprints);

    Task AddRangeAsync(List<FingerprintEntity> fingerprints);

}
