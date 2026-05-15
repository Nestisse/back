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
        return await Set.FirstOrDefaultAsync(a => a.Name == name);
    }

    public async Task<ArtistEntity?> Insert(ArtistEntity artist)
    {
        var entity = await Set.AddAsync(artist);
        await Context.SaveChangesAsync();
        return entity.Entity;
    }
}

