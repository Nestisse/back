using Entities;
using Microsoft.EntityFrameworkCore;
using Shared;

namespace Repositories;

public class AlbumRepository : GenericRepository<AlbumEntity>, IAlbumRepository<AlbumEntity>
{
    public AlbumRepository(AppDB context) : base(context) { }

    public async Task<AlbumEntity?> GetById(int id)
    {
        return await Set.FirstOrDefaultAsync(a => a.Id == id);
    }

    public async Task<AlbumEntity?> GetByIdWithMusics(int id)
    {
        return await Set
            .Include(a => a.Musics)
            .Include(a => a.Artist)
            .FirstOrDefaultAsync(a => a.Id == id);
    }

    public async Task<AlbumEntity?> GetByTitleAndArtistAsync(string title, int artistId)
    {
        return await Set
            .Include(a => a.Musics)
            .Include(a => a.Artist)
            .FirstOrDefaultAsync(a => a.Title == title && a.ArtistId == artistId);
    }

    public async Task<AlbumEntity?> Insert(AlbumEntity album)
    {
        var entity = await Set.AddAsync(album);
        await Context.SaveChangesAsync();
        return entity.Entity;
    }
}
