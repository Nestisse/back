using Entities;

namespace Shared;

public interface IAlbumRepository
{
    Task<AlbumEntity> GetByTitleAndArtistAsync(string title, int artistId);
    Task<AlbumEntity> Insert(AlbumEntity album);
}