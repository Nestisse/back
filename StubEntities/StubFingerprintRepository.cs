using System.Globalization;
using Shared;
using Entities;

namespace StubEntities;

public class StubFingerprintRepository : IFingerprintsRepository<FingerprintEntity>
{
    private readonly List<FingerprintEntity> _fingerprints;
    private readonly StubBlacklistedTokenRepository? _blacklist;
    private const string FingerprintsFolder = "Fingerprints";

    private static string GetFingerprintsCsvDirectory()
    {
        return StubCsvPathResolver.ResolveCsvDirectory(FingerprintsFolder);
    }

    public StubFingerprintRepository(StubBlacklistedTokenRepository? blacklist = null)
    {
        _blacklist = blacklist;
        var csvDirectory = GetFingerprintsCsvDirectory();
        var csvFiles = Directory
            .GetFiles(csvDirectory, "*.csv", SearchOption.TopDirectoryOnly)
            .OrderBy(path => path, StringComparer.OrdinalIgnoreCase)
            .ToList();

        _fingerprints = csvFiles
            .SelectMany(LoadFromCsv)
            .ToList();
    }

    public StubFingerprintRepository(string csvPath, StubBlacklistedTokenRepository? blacklist = null)
    {
        _blacklist = blacklist;
        _fingerprints = LoadFromCsv(csvPath);
    }

    public Task<List<FingerprintEntity>> GetMatches(long[] hashes)
    {
        var blocked = _blacklist?.BlacklistedTokens;
        var matches = _fingerprints.Where(f =>
            hashes.Contains(f.Token) && (blocked == null || !blocked.Contains(f.Token))).ToList();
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
