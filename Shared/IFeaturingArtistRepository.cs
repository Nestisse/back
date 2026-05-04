using Entities;

namespace Shared;

public interface IFeaturingArtistRepository
{
    Task<FeaturingArtistEntity> Insert(FeaturingArtistEntity entity);
}