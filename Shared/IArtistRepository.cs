namespace Shared;

public interface IArtistRepository<TInput, TOutput> where TInput : class where TOutput : class
{
    Task<TOutput?> GetById(int id);
    Task<TOutput?> GetByNameAsync(string name);
    Task<TOutput?> Insert(TInput artist);
}

public interface IArtistRepository<T> : IArtistRepository<T, T> where T : class
{
}

