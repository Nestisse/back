using Entities;
using Shared;

namespace Repositories;

public class FeaturingArtistRepository : GenericRepository<FeaturingArtistEntity>, IFeaturingArtistRepository
{
    public FeaturingArtistRepository(AppDB context) : base(context) { }
}