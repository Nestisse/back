using Entities;
using Shared;
using Microsoft.EntityFrameworkCore;

namespace Repositories;

public class AlbumRepository : GenericRepository<AlbumEntity>, IAlbumRepository
{
    public AlbumRepository(AppDB context) : base(context) { }

    public async Task<AlbumEntity?> GetByTitleAndArtistAsync(string title, int artistId) // Nullable
    {
        // On utilise 'Set' de la classe mère
        return await Set.FirstOrDefaultAsync(a => a.Title == title && a.ArtistId == artistId);
    }
}