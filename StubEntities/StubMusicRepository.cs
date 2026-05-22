using System.Globalization;
using Entities;
using Shared;

namespace StubEntities;

public class StubMusicRepository : IMusicPersistenceRepository<MusicEntity>
{
    private readonly List<MusicEntity> _musics;

    public StubMusicRepository()
    {
        _musics = StubCatalog.Instance.Musics;
    }

    public StubMusicRepository(string csvPath)
    {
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

    public Task DeleteAsync(int id)
    {
        _musics.RemoveAll(m => m.Id == id);
        return Task.CompletedTask;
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
