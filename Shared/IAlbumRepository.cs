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
    Task<List<T>> ListForCatalogAsync();

    Task<T?> UpdateAsync(T album);
}

