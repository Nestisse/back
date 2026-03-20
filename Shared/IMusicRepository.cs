namespace Shared;

public interface IMusicRepository<TInput, TOutput> where TInput : class where TOutput : class
{
    Task<TOutput?> GetById(int id);
    Task<TOutput?> Insert(TInput music);
}


public interface IMusicRepository<T> : IMusicRepository<T, T> where T : class
{
}