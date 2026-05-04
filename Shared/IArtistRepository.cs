using Entities;

namespace Shared;

public interface IArtistRepository
{
    Task<ArtistEntity> GetByNameAsync(string name);
    Task<ArtistEntity> Insert(ArtistEntity artist);
}