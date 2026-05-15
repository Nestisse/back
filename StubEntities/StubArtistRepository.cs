using System.Globalization;
using Entities;
using Shared;

namespace StubEntities;

public class StubArtistRepository : IArtistRepository<ArtistEntity>
{
    private readonly List<ArtistEntity> _artists;

    public StubArtistRepository()
    {
        _artists = StubCatalog.Instance.Artists;
    }

    public StubArtistRepository(string csvPath)
    {
        _artists = LoadFromCsv(csvPath);
    }

    public Task<ArtistEntity?> GetById(int id)
    {
        var artist = _artists.FirstOrDefault(a => a.Id == id);
        return Task.FromResult<ArtistEntity?>(artist);
    }

    public Task<ArtistEntity?> GetByNameAsync(string name)
    {
        var artist = _artists.FirstOrDefault(a => a.Name == name);
        return Task.FromResult<ArtistEntity?>(artist);
    }

    public Task<ArtistEntity?> Insert(ArtistEntity artist)
    {
        var newId = _artists.Count == 0 ? 1 : _artists.Max(a => a.Id) + 1;
        artist.Id = newId;
        _artists.Add(artist);
        return Task.FromResult<ArtistEntity?>(artist);
    }

    private static List<ArtistEntity> LoadFromCsv(string csvPath)
    {
        return StubCsvLoader.Load(
            csvPath,
            "Id",
            2,
            parts => new ArtistEntity
            {
                Id = int.Parse(parts[0], CultureInfo.InvariantCulture),
                Name = parts[1]
            });
    }
}
