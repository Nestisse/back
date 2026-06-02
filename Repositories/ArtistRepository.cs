using Entities;
using Microsoft.EntityFrameworkCore;
using Shared;

namespace Repositories;

public class ArtistRepository : GenericRepository<ArtistEntity>, IArtistRepository<ArtistEntity>
{
    public ArtistRepository(AppDB context) : base(context) { }

    public async Task<ArtistEntity?> GetById(int id)
    {
        return await Set.FirstOrDefaultAsync(a => a.Id == id);
    }

    public async Task<ArtistEntity?> GetByNameAsync(string name)
    {
        var trimmed = name.Trim();
        var key = trimmed.ToLower();
        return await Set.FirstOrDefaultAsync(a => a.Name.ToLower() == key);
    }

    public async Task<List<ArtistEntity>> SearchByNameAsync(string query, int limit = 15)
    {
        var trimmed = query.Trim();
        if (trimmed.Length == 0)
        {
            return [];
        }

        var pattern = $"%{trimmed}%";
        return await Set
            .Where(a => EF.Functions.ILike(a.Name, pattern))
            .OrderBy(a => a.Name)
            .Take(limit)
            .ToListAsync();
    }

    public async Task<ArtistEntity?> Insert(ArtistEntity artist)
    {
        var entity = await Set.AddAsync(artist);
        await Context.SaveChangesAsync();
        return entity.Entity;
    }
}

