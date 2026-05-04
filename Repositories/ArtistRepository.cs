using Entities;
using Shared;
using Microsoft.EntityFrameworkCore;

namespace Repositories;

public class ArtistRepository : GenericRepository<ArtistEntity>, IArtistRepository
{
    public ArtistRepository(AppDB context) : base(context) { }

    public async Task<ArtistEntity?> GetByNameAsync(string name) // Nullable
    {
        // On utilise 'Set' de la classe mère
        return await Set.FirstOrDefaultAsync(a => a.Name == name);
    }
}