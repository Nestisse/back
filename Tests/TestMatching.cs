using Services;
using Dto.Query;
using StubEntities;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;

namespace Tests;

public class TestMatching
{
    private readonly MatchingService _matchingService;

    public TestMatching()
    {
        var repository = new StubFingerprintRepository(GetCsvPath());
        var logger = NullLogger<MatchingService>.Instance;
        _matchingService = new MatchingService(repository, logger);
    }

    private static string GetCsvPath()
    {
        return Path.Combine(AppContext.BaseDirectory, "TestData", "fingerprints", "matching_dataset.csv");
    }

    [Fact]
    public async Task FindBestMatch_WithMatchingFingerprints_ReturnsCorrectMusicId()
    {
        // Arrange
        var queryFingerprints = new List<QueryFingerprintDto>
        {
            new QueryFingerprintDto { Token = 1001, AnchorTime = 100 },
            new QueryFingerprintDto { Token = 1002, AnchorTime = 200 },
            new QueryFingerprintDto { Token = 1003, AnchorTime = 300 },
            new QueryFingerprintDto { Token = 1004, AnchorTime = 400 },
            new QueryFingerprintDto { Token = 1005, AnchorTime = 500 }
        };

        var query = new MatchQueryDto { Fingerprints = queryFingerprints };

        // Act
        var result = await _matchingService.FindBestMatch(query);

        // Assert
        Assert.Equal(42, result);
    }

    [Fact]
    public async Task FindBestMatch_WithNoMatches_ReturnsNull()
    {
        // Arrange
        var queryFingerprints = new List<QueryFingerprintDto>
        {
            new QueryFingerprintDto { Token = 5001, AnchorTime = 100 }
        };

        var query = new MatchQueryDto { Fingerprints = queryFingerprints };

        // Act
        var result = await _matchingService.FindBestMatch(query);

        // Assert
        Assert.Null(result);
    }

    [Fact]
    public async Task FindBestMatch_WithSingleCandidateMusic_ReturnsCandidateMusicId()
    {
        // Arrange
        var queryFingerprints = new List<QueryFingerprintDto>
        {
            new QueryFingerprintDto { Token = 2001, AnchorTime = 100 },
            new QueryFingerprintDto { Token = 2002, AnchorTime = 200 },
            new QueryFingerprintDto { Token = 2003, AnchorTime = 300 },
            new QueryFingerprintDto { Token = 2004, AnchorTime = 400 },
            new QueryFingerprintDto { Token = 2005, AnchorTime = 500 }
        };

        var query = new MatchQueryDto { Fingerprints = queryFingerprints };

        // Act
        var result = await _matchingService.FindBestMatch(query);

        // Assert
        Assert.Equal(99, result);
    }

    [Fact]
    public async Task FindBestMatch_WithMultipleMusicIds_ReturnsHighestMatchCount()
    {
        // Arrange
        var queryFingerprints = new List<QueryFingerprintDto>
        {
            new QueryFingerprintDto { Token = 3001, AnchorTime = 100 },
            new QueryFingerprintDto { Token = 3002, AnchorTime = 200 },
            new QueryFingerprintDto { Token = 3003, AnchorTime = 300 },
            new QueryFingerprintDto { Token = 3004, AnchorTime = 400 },
            new QueryFingerprintDto { Token = 3005, AnchorTime = 500 },
            new QueryFingerprintDto { Token = 3006, AnchorTime = 600 }
        };

        var query = new MatchQueryDto { Fingerprints = queryFingerprints };

        // Act
        var result = await _matchingService.FindBestMatch(query);

        // Assert
        Assert.Equal(10, result);
    }

    [Fact]
    public async Task FindBestMatch_WithExactlyMinimumMatches_ReturnsCorrectMusicId()
    {
        // Arrange - MIN_MATCH_COUNT is 5
        var queryFingerprints = new List<QueryFingerprintDto>
        {
            new QueryFingerprintDto { Token = 4001, AnchorTime = 100 },
            new QueryFingerprintDto { Token = 4002, AnchorTime = 200 },
            new QueryFingerprintDto { Token = 4003, AnchorTime = 300 },
            new QueryFingerprintDto { Token = 4004, AnchorTime = 400 },
            new QueryFingerprintDto { Token = 4005, AnchorTime = 500 }
        };

        var query = new MatchQueryDto { Fingerprints = queryFingerprints };

        // Act
        var result = await _matchingService.FindBestMatch(query);

        // Assert
        Assert.Equal(55, result);
    }

    [Fact]
    public async Task FindBestMatch_WithSharedFingerprintsAndCloseScores_ReturnsNull()
    {
        // Arrange: same tokens present on 2 musics with close scores.
        var queryFingerprints = new List<QueryFingerprintDto>
        {
            new QueryFingerprintDto { Token = 7101, AnchorTime = 100 },
            new QueryFingerprintDto { Token = 7102, AnchorTime = 200 },
            new QueryFingerprintDto { Token = 7103, AnchorTime = 300 },
            new QueryFingerprintDto { Token = 7104, AnchorTime = 400 },
            new QueryFingerprintDto { Token = 7105, AnchorTime = 500 },
            new QueryFingerprintDto { Token = 7106, AnchorTime = 600 },
            new QueryFingerprintDto { Token = 7107, AnchorTime = 700 },
            new QueryFingerprintDto { Token = 7108, AnchorTime = 800 },
            new QueryFingerprintDto { Token = 7109, AnchorTime = 900 },
            new QueryFingerprintDto { Token = 7110, AnchorTime = 1000 },
            new QueryFingerprintDto { Token = 7111, AnchorTime = 1100 },
            new QueryFingerprintDto { Token = 7112, AnchorTime = 1200 }
        };

        var query = new MatchQueryDto { Fingerprints = queryFingerprints };

        // Act
        var result = await _matchingService.FindBestMatch(query);

        // Assert — scores trop proches : ratio gagnant / second < MinimumWinnerRatio
        Assert.Null(result);
    }

    [Fact]
    public async Task FindBestMatch_WithSharedFingerprintsAndCloseScores_WithGoldenOverride_ReturnsBestMatch()
    {
        // Arrange: same query as close-scores test, but enable the golden override
        // so a strong absolute best score wins even when the ratio rule fails.
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Matching:MinimumScore"] = "5",
                ["Matching:MinimumWinnerRatio"] = "1.5",
                ["Matching:GoldenMinimumScore"] = "10",
            })
            .Build();

        var repository = new StubFingerprintRepository(GetCsvPath());
        var logger = NullLogger<MatchingService>.Instance;
        var sut = new MatchingService(repository, logger, telemetry: null, configuration: config);

        var queryFingerprints = new List<QueryFingerprintDto>
        {
            new QueryFingerprintDto { Token = 7101, AnchorTime = 100 },
            new QueryFingerprintDto { Token = 7102, AnchorTime = 200 },
            new QueryFingerprintDto { Token = 7103, AnchorTime = 300 },
            new QueryFingerprintDto { Token = 7104, AnchorTime = 400 },
            new QueryFingerprintDto { Token = 7105, AnchorTime = 500 },
            new QueryFingerprintDto { Token = 7106, AnchorTime = 600 },
            new QueryFingerprintDto { Token = 7107, AnchorTime = 700 },
            new QueryFingerprintDto { Token = 7108, AnchorTime = 800 },
            new QueryFingerprintDto { Token = 7109, AnchorTime = 900 },
            new QueryFingerprintDto { Token = 7110, AnchorTime = 1000 },
            new QueryFingerprintDto { Token = 7111, AnchorTime = 1100 },
            new QueryFingerprintDto { Token = 7112, AnchorTime = 1200 }
        };

        var query = new MatchQueryDto { Fingerprints = queryFingerprints };

        // Act
        var result = await sut.FindBestMatch(query);

        // Assert: should accept best match even if ratio is not respected
        Assert.NotNull(result);
    }

    [Fact]
    public async Task FindBestMatch_WithSharedFingerprintsAndDominantWinner_ReturnsWinnerMusicId()
    {
        // Arrange: same tokens present on 2 musics but clear winner (12 vs 7 => ratio > 1.5)
        var queryFingerprints = new List<QueryFingerprintDto>
        {
            new QueryFingerprintDto { Token = 7201, AnchorTime = 100 },
            new QueryFingerprintDto { Token = 7202, AnchorTime = 200 },
            new QueryFingerprintDto { Token = 7203, AnchorTime = 300 },
            new QueryFingerprintDto { Token = 7204, AnchorTime = 400 },
            new QueryFingerprintDto { Token = 7205, AnchorTime = 500 },
            new QueryFingerprintDto { Token = 7206, AnchorTime = 600 },
            new QueryFingerprintDto { Token = 7207, AnchorTime = 700 },
            new QueryFingerprintDto { Token = 7208, AnchorTime = 800 },
            new QueryFingerprintDto { Token = 7209, AnchorTime = 900 },
            new QueryFingerprintDto { Token = 7210, AnchorTime = 1000 },
            new QueryFingerprintDto { Token = 7211, AnchorTime = 1100 },
            new QueryFingerprintDto { Token = 7212, AnchorTime = 1200 }
        };

        var query = new MatchQueryDto { Fingerprints = queryFingerprints };

        // Act
        var result = await _matchingService.FindBestMatch(query);

        // Assert
        Assert.Equal(71, result);
    }
}
