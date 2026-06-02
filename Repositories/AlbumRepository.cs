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
            .ThenInclude(m => m.FeaturingArtists)
            .Include(a => a.Artist)
            .FirstOrDefaultAsync(a => a.Id == id);
    }

    public async Task<AlbumEntity?> GetByTitleAndArtistAsync(string title, int artistId)
    {
        var trimmed = title.Trim();
        var key = trimmed.ToLower();
        return await Set
            .Include(a => a.Musics)
            .Include(a => a.Artist)
            .FirstOrDefaultAsync(a =>
                a.ArtistId == artistId && a.Title.ToLower() == key);
    }

    public async Task<AlbumEntity?> Insert(AlbumEntity album)
    {
        var entity = await Set.AddAsync(album);
        await Context.SaveChangesAsync();
        return entity.Entity;
    }

    public async Task<PagedResult<AlbumEntity>> ListForCatalogPageAsync(AlbumCatalogQuery query)
    {
        ArgumentNullException.ThrowIfNull(query);

        IQueryable<AlbumEntity> baseQuery = Set
            .AsNoTracking()
            .Include(a => a.Artist)
            .Include(a => a.Musics);

        baseQuery = ApplySearch(baseQuery, query.Search);
        baseQuery = ApplySort(baseQuery, query.SortBy, query.SortDir);

        var totalCount = await baseQuery.CountAsync();
        var page = query.Page;
        var pageSize = query.PageSize;

        if (totalCount > 0)
        {
            var totalPages = (int)Math.Ceiling(totalCount / (double)pageSize);
            if (page > totalPages)
            {
                page = totalPages;
            }
        }

        var items = await baseQuery
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        return new PagedResult<AlbumEntity>
        {
            Items = items,
            TotalCount = totalCount,
            Page = page,
            PageSize = pageSize,
        };
    }

    public Task<int> CountMusicsAsync()
    {
        var db = (AppDB)Context;
        return db.Musics.CountAsync();
    }

    private static IQueryable<AlbumEntity> ApplySearch(
        IQueryable<AlbumEntity> query,
        string search)
    {
        var term = search.Trim();
        if (term.Length == 0)
        {
            return query;
        }

        var pattern = $"%{term}%";
        return query.Where(a =>
            EF.Functions.ILike(a.Title, pattern) ||
            (a.Artist != null && EF.Functions.ILike(a.Artist.Name, pattern)));
    }

    private static IQueryable<AlbumEntity> ApplySort(
        IQueryable<AlbumEntity> query,
        string sortBy,
        string sortDir)
    {
        var descending = sortDir == "desc";

        return sortBy switch
        {
            "artist" => descending
                ? query
                    .OrderByDescending(a => a.Artist!.Name)
                    .ThenByDescending(a => a.Title)
                : query
                    .OrderBy(a => a.Artist!.Name)
                    .ThenBy(a => a.Title),
            "tracks" => descending
                ? query
                    .OrderByDescending(a => a.Musics.Count)
                    .ThenByDescending(a => a.Title)
                : query
                    .OrderBy(a => a.Musics.Count)
                    .ThenBy(a => a.Title),
            "year" => descending
                ? query
                    .OrderByDescending(a => a.ReleaseYear)
                    .ThenByDescending(a => a.Title)
                : query
                    .OrderBy(a => a.ReleaseYear)
                    .ThenBy(a => a.Title),
            _ => descending
                ? query.OrderByDescending(a => a.Title)
                : query.OrderBy(a => a.Title),
        };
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

    public Task<AlbumEntity?> UpdateCatalogAsync(
        int id,
        string title,
        string mainArtistName,
        string coverImageUrl,
        int? releaseYear)
    {
        var db = (AppDB)Context;
        return db.ExecuteInTransactionAsync(async () =>
        {
            var existing = await Set
                .Include(a => a.Artist)
                .Include(a => a.Musics)
                .FirstOrDefaultAsync(a => a.Id == id);

            if (existing == null)
            {
                return null;
            }

            var trimmedTitle = title.Trim();
            var artist = await GetOrCreateArtistAsync(db, mainArtistName);

            var conflict = await Set.FirstOrDefaultAsync(a =>
                a.Title == trimmedTitle && a.ArtistId == artist.Id);
            if (conflict != null && conflict.Id != id)
            {
                throw new InvalidOperationException(
                    $"An album titled \"{trimmedTitle}\" already exists for artist \"{artist.Name}\".");
            }

            existing.Title = trimmedTitle;
            existing.ArtistId = artist.Id;
            existing.Artist = artist;
            existing.CoverImageUrl = coverImageUrl;
            if (releaseYear.HasValue)
            {
                existing.ReleaseYear = releaseYear.Value;
            }

            await Context.SaveChangesAsync();
            return existing;
        });
    }

    public Task<bool> DeleteAsync(int id)
    {
        var db = (AppDB)Context;
        return db.ExecuteInTransactionAsync(() => DeleteAlbumCoreAsync(db, id));
    }

    public Task<AlbumBulkDeleteResult> DeleteManyAsync(IReadOnlyList<int> ids)
    {
        var db = (AppDB)Context;
        return db.ExecuteInTransactionAsync(async () =>
        {
            var deleted = new List<int>();
            var notFound = new List<int>();

            foreach (var id in ids.Distinct())
            {
                if (await DeleteAlbumCoreAsync(db, id))
                {
                    deleted.Add(id);
                }
                else
                {
                    notFound.Add(id);
                }
            }

            return new AlbumBulkDeleteResult
            {
                DeletedIds = deleted,
                NotFoundIds = notFound,
            };
        });
    }

    private async Task<bool> DeleteAlbumCoreAsync(AppDB db, int id)
    {
        var album = await Set.FirstOrDefaultAsync(a => a.Id == id);
        if (album == null)
        {
            return false;
        }

        var artistId = album.ArtistId;
        var keepArtist =
            await db.Albums.AnyAsync(a => a.ArtistId == artistId && a.Id != id)
            || await db.Musics.AnyAsync(m =>
                m.AlbumId != id && m.FeaturingArtists.Any(a => a.Id == artistId));

        // Musics, Fingerprints, and MusicFeaturingArtists for this album: FK CASCADE on delete.
        Set.Remove(album);

        if (!keepArtist)
        {
            var artist = await db.Artists.FindAsync(artistId);
            if (artist != null)
            {
                db.Artists.Remove(artist);
            }
        }

        await Context.SaveChangesAsync();
        return true;
    }

    private static async Task<ArtistEntity> GetOrCreateArtistAsync(AppDB db, string mainArtistName)
    {
        var name = mainArtistName.Trim();
        var key = name.ToLower();
        var existing = await db.Artists.FirstOrDefaultAsync(a => a.Name.ToLower() == key);
        if (existing != null)
        {
            return existing;
        }

        var artist = new ArtistEntity { Name = name };
        await db.Artists.AddAsync(artist);
        return artist;
    }
}
