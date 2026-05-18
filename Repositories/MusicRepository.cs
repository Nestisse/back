using Shared;
using Entities;
using Microsoft.EntityFrameworkCore;

namespace Repositories;

public class MusicRepository : GenericRepository<MusicEntity>, IMusicPersistenceRepository<MusicEntity>
{
    private readonly AppDB _db;

    public MusicRepository(AppDB context) : base(context)
    {
        _db = context;
    }

    public async Task<MusicEntity?> GetById(int id)
    {
        return await Set
            .Include(m => m.Album)
            .ThenInclude(a => a!.Artist)
            .Include(m => m.FeaturingArtists)
            .FirstOrDefaultAsync(m => m.Id == id);
    }

    public async Task<MusicEntity?> GetByTitleAndAlbumAsync(string title, int albumId)
    {
        return await Set
            .Include(m => m.Album)
            .ThenInclude(a => a!.Artist)
            .Include(m => m.FeaturingArtists)
            .FirstOrDefaultAsync(m => m.Title == title && m.AlbumId == albumId);
    }

    public async Task<MusicEntity?> Insert(MusicEntity music)
    {
        var entity = await Set.AddAsync(music);
        await Context.SaveChangesAsync();
        return entity.Entity;
    }

    public async Task<bool> DeleteAsync(int id)
    {
        await using var transaction = await _db.Database.BeginTransactionAsync();

        var music = await Set
            .Include(m => m.FeaturingArtists)
            .FirstOrDefaultAsync(m => m.Id == id);

        if (music == null)
        {
            await transaction.RollbackAsync();
            return false;
        }

        var albumId = music.AlbumId;

        var fingerprints = await _db.Fingerprints
            .Where(f => f.MusicId == id)
            .ToListAsync();

        if (fingerprints.Count > 0)
        {
            _db.Fingerprints.RemoveRange(fingerprints);
        }

        Set.Remove(music);
        await _db.SaveChangesAsync();

        var remainingTracks = await Set.CountAsync(m => m.AlbumId == albumId);
        if (remainingTracks == 0)
        {
            var album = await _db.Albums.FindAsync(albumId);
            if (album != null)
            {
                _db.Albums.Remove(album);
                await _db.SaveChangesAsync();
            }
        }

        await transaction.CommitAsync();
        return true;
    }
}
