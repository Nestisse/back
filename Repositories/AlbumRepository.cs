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

    public async Task<List<AlbumEntity>> ListForCatalogAsync()
    {
        return await Set
            .AsNoTracking()
            .Include(a => a.Artist)
            .Include(a => a.Musics)
            .OrderBy(a => a.Artist!.Name)
            .ThenBy(a => a.Title)
            .ToListAsync();
    }

    public async Task<AlbumEntity?> UpdateAsync(AlbumEntity album)
    {
        var existing = await Set
            .Include(a => a.Artist)
            .Include(a => a.Musics)
            .FirstOrDefaultAsync(a => a.Id == album.Id);

        if (existing == null)
        {
            return null;
        }

        existing.Title = album.Title;
        existing.ArtistId = album.ArtistId;
        existing.CoverImageUrl = album.CoverImageUrl;
        existing.ReleaseYear = album.ReleaseYear;
        await Context.SaveChangesAsync();
        return existing;
    }
}
