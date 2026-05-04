using Entities;

namespace Shared;

public interface IMusicRepository<TInput, TOutput> where TInput : class where TOutput : class
{
    Task<TOutput?> GetById(int id);
    Task<TOutput?> Insert(TInput music);
}


public interface IMusicRepository<T> : IMusicRepository<T, T> where T : class
{
    Task<T?> GetByTitleAndAlbumAsync(string title, int albumId);
}

public interface IMusicRepository
{
    Task<MusicEntity> Insert(MusicEntity music);
    Task<MusicEntity> GetById(int id);
    Task<MusicEntity?> GetByTitleAndAlbumAsync(string title, int albumId);

}