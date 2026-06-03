namespace Shared;

/// <summary>Lecture d'un morceau par identifiant (DTO ou entité).</summary>
public interface IMusicRepository<T> where T : class
{
    Task<T?> GetById(int id);

    /// <summary>Same graph as GetById, loaded with AsNoTracking (read-only).</summary>
    Task<T?> GetByIdReadOnlyAsync(int id);
}

/// <summary>Persistance et requêtes métier sur les entités Music.</summary>
public interface IMusicPersistenceRepository<T> : IMusicRepository<T> where T : class
{
    Task<T?> Insert(T entity);

    Task<T?> GetByTitleAndAlbumAsync(string title, int albumId);

    Task DeleteAsync(int id);

    /// <summary>
    /// Crée morceau, album/artistes et fingerprints en une transaction atomique.
    /// </summary>
    Task<T?> CreateCatalogAsync(MusicCatalogCreate create);
}
