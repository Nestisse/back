using Entities;
using Microsoft.EntityFrameworkCore;
using Shared;

namespace Repositories;

public class MusicRepository : GenericRepository<MusicEntity>, IMusicPersistenceRepository<MusicEntity>
{
    public MusicRepository(AppDB context) : base(context) { }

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

    public async Task DeleteAsync(int id)
    {
        var entity = await Set.FindAsync(id);
        if (entity == null)
        {
            return;
        }

        // Fingerprints for this music are removed by FK ON DELETE CASCADE (see InitialMigrations).
        Set.Remove(entity);
        await Context.SaveChangesAsync();
    }

    public Task<MusicEntity?> CreateCatalogAsync(MusicCatalogCreate create)
    {
        var db = (AppDB)Context;
        return db.ExecuteInTransactionAsync(async () =>
        {
            ArgumentNullException.ThrowIfNull(create);

            if (create.Fingerprints.Count == 0)
            {
                throw new ArgumentException("At least one fingerprint is required.");
            }

            var title = create.Title.Trim();
            var albumTitle = string.IsNullOrWhiteSpace(create.AlbumTitle)
                ? title
                : create.AlbumTitle.Trim();

            var mainArtist = await GetOrCreateArtistAsync(db, create.MainArtistName);
            var album = await GetOrCreateAlbumAsync(
                db,
                albumTitle,
                mainArtist,
                create.CoverImageUrl,
                create.ReleaseYear);

            await Context.SaveChangesAsync();

            var existing = await Set.FirstOrDefaultAsync(m =>
                m.Title == title && m.AlbumId == album.Id);
            if (existing != null)
            {
                throw new InvalidOperationException(
                    $"\"{title}\" already exists on album \"{album.Title}\".");
            }

            var featuring = new List<ArtistEntity>();
            foreach (var name in create.FeaturingArtistNames)
            {
                if (string.IsNullOrWhiteSpace(name))
                {
                    continue;
                }

                featuring.Add(await GetOrCreateArtistAsync(db, name));
            }

            var music = new MusicEntity
            {
                Title = title,
                Duration = create.Duration,
                Album = album,
                FeaturingArtists = featuring,
            };

            await Set.AddAsync(music);

            var fingerprintEntities = create.Fingerprints
                .GroupBy(f => (f.Token, f.AnchorTime))
                .Select(g => g.First())
                .Select(f => new FingerprintEntity
                {
                    Music = music,
                    Token = f.Token,
                    AnchorTime = f.AnchorTime,
                })
                .ToList();

            if (fingerprintEntities.Count == 0)
            {
                throw new ArgumentException("At least one unique fingerprint is required.");
            }

            await db.Fingerprints.AddRangeAsync(fingerprintEntities);
            await Context.SaveChangesAsync();

            return await GetById(music.Id);
        });
    }

    private static async Task<ArtistEntity> GetOrCreateArtistAsync(AppDB db, string artistName)
    {
        var name = artistName.Trim();
        var existing = await db.Artists.FirstOrDefaultAsync(a => a.Name == name);
        if (existing != null)
        {
            return existing;
        }

        var artist = new ArtistEntity { Name = name };
        await db.Artists.AddAsync(artist);
        return artist;
    }

    private static async Task<AlbumEntity> GetOrCreateAlbumAsync(
        AppDB db,
        string title,
        ArtistEntity mainArtist,
        string coverImageUrl,
        int? releaseYear)
    {
        var trimmedTitle = title.Trim();
        var existing = await db.Albums.FirstOrDefaultAsync(a =>
            a.Title == trimmedTitle && a.ArtistId == mainArtist.Id);
        if (existing != null)
        {
            return existing;
        }

        var album = new AlbumEntity
        {
            Title = trimmedTitle,
            ArtistId = mainArtist.Id,
            Artist = mainArtist,
            CoverImageUrl = coverImageUrl ?? string.Empty,
            ReleaseYear = NormalizeYear(releaseYear),
        };

        await db.Albums.AddAsync(album);
        return album;
    }

    private static int NormalizeYear(int? year)
    {
        var y = year ?? DateTime.UtcNow.Year;
        return Math.Clamp(y, 1800, 3000);
    }
}
