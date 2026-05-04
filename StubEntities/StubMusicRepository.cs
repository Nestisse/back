using System.Globalization;
using Entities;
using Shared;

namespace StubEntities;

public class StubMusicRepository : IMusicRepository<MusicEntity>
{
    private readonly List<MusicEntity> _musics;

    public StubMusicRepository()
    {
        _musics = LoadFromCsv(StubCsvPathResolver.ResolveCsvPath("Musics", "musics.csv"));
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

    private static List<MusicEntity> LoadFromCsv(string csvPath)
    {
        return StubCsvLoader.Load(
            csvPath,
            "Id",
            3,
            parts => new MusicEntity
            {
                Id = int.Parse(parts[0], CultureInfo.InvariantCulture),
                Title = parts[1],
                Duration = float.Parse(parts[2], CultureInfo.InvariantCulture),
                AlbumId = parts.Length >= 4
                    ? int.Parse(parts[3], CultureInfo.InvariantCulture)
                    : 0
            });
    }

}
