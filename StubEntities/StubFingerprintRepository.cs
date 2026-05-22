using System.Globalization;
using Shared;
using Entities;

namespace StubEntities;

public class StubFingerprintRepository : IFingerprintsRepository<FingerprintEntity>
{
    private readonly List<FingerprintEntity> _fingerprints;
    private const string FingerprintsFolder = "Fingerprints";

    private static string GetFingerprintsCsvDirectory()
    {
        return StubCsvPathResolver.ResolveCsvDirectory(FingerprintsFolder);
    }

    public StubFingerprintRepository()
    {
        var csvDirectory = GetFingerprintsCsvDirectory();
        var csvFiles = Directory
            .GetFiles(csvDirectory, "*.csv", SearchOption.TopDirectoryOnly)
            .OrderBy(path => path, StringComparer.OrdinalIgnoreCase)
            .ToList();

        _fingerprints = csvFiles
            .SelectMany(LoadFromCsv)
            .ToList();
    }

    public StubFingerprintRepository(string csvPath)
    {
        _fingerprints = LoadFromCsv(csvPath);
    }

    public Task<List<FingerprintEntity>> GetMatches(List<long> hashes)
    {
        var matches = _fingerprints.Where(f => hashes.Contains(f.Token)).ToList();
        return Task.FromResult(matches);
    }

    public Task InsertBatch(List<FingerprintEntity> fingerprints)
    {
        _fingerprints.AddRange(fingerprints);
        return Task.CompletedTask;
    }

    public Task<bool> HasForMusicAsync(int musicId)
    {
        return Task.FromResult(_fingerprints.Any(f => f.MusicId == musicId));
    }

    public Task DeleteForMusicAsync(int musicId)
    {
        _fingerprints.RemoveAll(f => f.MusicId == musicId);
        return Task.CompletedTask;
    }

    private static List<FingerprintEntity> LoadFromCsv(string csvPath)
    {
        return StubCsvLoader.Load(
            csvPath,
            "MusicId",
            3,
            parts => new FingerprintEntity
            {
                MusicId = int.Parse(parts[0], CultureInfo.InvariantCulture),
                Token = long.Parse(parts[1], CultureInfo.InvariantCulture),
                AnchorTime = int.Parse(parts[2], CultureInfo.InvariantCulture)
            });
    }

}
