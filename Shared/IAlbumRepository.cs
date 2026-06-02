namespace Shared;

public interface IAlbumRepository<TInput, TOutput> where TInput : class where TOutput : class
{
    Task<TOutput?> GetById(int id);
    Task<TOutput?> GetByIdWithMusics(int id);
    Task<TOutput?> GetByTitleAndArtistAsync(string title, int artistId);
    Task<TOutput?> Insert(TInput album);
}

public interface IAlbumRepository<T> : IAlbumRepository<T, T> where T : class
{
    Task<PagedResult<T>> ListForCatalogPageAsync(AlbumCatalogQuery query);

    Task<int> CountMusicsAsync();

    Task<T?> UpdateAsync(T album);

    /// <summary>
    /// Met à jour l'album et résout/crée l'artiste principal en une transaction atomique.
    /// </summary>
    Task<T?> UpdateCatalogAsync(
        int id,
        string title,
        string mainArtistName,
        string coverImageUrl,
        int? releaseYear);

    Task<bool> DeleteAsync(int id);

    Task<AlbumBulkDeleteResult> DeleteManyAsync(IReadOnlyList<int> ids);
}

public sealed class AlbumBulkDeleteResult
{
    public required IReadOnlyList<int> DeletedIds { get; init; }

    public required IReadOnlyList<int> NotFoundIds { get; init; }
}

