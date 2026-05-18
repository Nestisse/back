using System.Globalization;
using Entities;
using Shared;

namespace StubEntities;

public class StubMusicRepository : IMusicPersistenceRepository<MusicEntity>
{
    private readonly List<MusicEntity> _musics;
    private readonly StubCatalog _catalog;

    public StubMusicRepository()
    {
        _catalog = StubCatalog.Instance;
        _musics = _catalog.Musics;
    }

    public StubMusicRepository(string csvPath)
    {
        _catalog = StubCatalog.Instance;
        _musics = LoadFromCsv(csvPath);
    }

    public Task<MusicEntity?> GetById(int id)
    {
        var music = _musics.FirstOrDefault(m => m.Id == id);
        return Task.FromResult<MusicEntity?>(music);
    }

    public Task<MusicEntity?> GetByTitleAndAlbumAsync(string title, int albumId)
    {
        var music = _musics.FirstOrDefault(m => m.Title == title && m.AlbumId == albumId);
        return Task.FromResult<MusicEntity?>(music);
    }

    public Task<MusicEntity?> Insert(MusicEntity music)
    {
        var newId = _musics.Count == 0 ? 1 : _musics.Max(m => m.Id) + 1;
        music.Id = newId;
        _musics.Add(music);
        return Task.FromResult<MusicEntity?>(music);
    }

    public Task<bool> DeleteAsync(int id)
    {
        var music = _musics.FirstOrDefault(m => m.Id == id);
        if (music == null)
        {
            return Task.FromResult(false);
        }

        var albumId = music.AlbumId;
        _musics.Remove(music);

        if (!_musics.Any(m => m.AlbumId == albumId))
        {
            var album = _catalog.Albums.FirstOrDefault(a => a.Id == albumId);
            if (album != null)
            {
                _catalog.Albums.Remove(album);
            }
        }

        return Task.FromResult(true);
    }

    private static List<MusicEntity> LoadFromCsv(string csvPath)
    {
        return StubCsvLoader.Load(
            csvPath,
            "Id",
            4,
            parts => new MusicEntity
            {
                Id = int.Parse(parts[0], CultureInfo.InvariantCulture),
                Title = parts[1],
                Duration = (int)Math.Round(float.Parse(parts[2], CultureInfo.InvariantCulture)),
                AlbumId = int.Parse(parts[3], CultureInfo.InvariantCulture)
            });
    }
}
