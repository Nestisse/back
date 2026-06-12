using Services;
using Services.Matching;
using Dto.Query;
using StubEntities;
using Shared;
using Shared.Observability.Match;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Options;
using Shared.Session;

namespace Tests;

public class TestMatching
{
    private readonly BatchMatchingOrchestrator _orchestrator;
    private readonly MatchingSessionStore _sessionStore;
    private static readonly MatchingOptions DefaultOptions = new()
    {
        MinimumScore = 5,
        MinimumWinnerRatio = 1.5,
        GoldenMinimumScore = 50
    };

    public TestMatching()
    {
        _sessionStore = new MatchingSessionStore(NullLogger<MatchingSessionStore>.Instance);
        _orchestrator = CreateOrchestrator(_sessionStore, DefaultOptions);
    }

    private static string GetCsvPath()
    {
        return Path.Combine(AppContext.BaseDirectory, "TestData", "fingerprints", "matching_dataset.csv");
    }

    private static BatchMatchingOrchestrator CreateOrchestrator(
        MatchingSessionStore sessionStore,
        MatchingOptions options,
        StubBlacklistedTokenRepository? blacklist = null)
    {
        blacklist ??= new StubBlacklistedTokenRepository();
        return new BatchMatchingOrchestrator(
            new StubFingerprintRepository(GetCsvPath(), blacklist),
            sessionStore,
            new VoteBasedMatcher(),
            new MatchRuleEvaluator(NullLogger<MatchRuleEvaluator>.Instance, Options.Create(options)),
            new NullMatchTelemetry(),
            NullLogger<BatchMatchingOrchestrator>.Instance);
    }

    private Guid CreateSessionId() => _sessionStore.CreateSession();

    [Fact]
    public async Task FindBestMatch_WithMatchingFingerprints_ReturnsCorrectMusicId()
    {
        var sessionId = CreateSessionId();
        var result = await _orchestrator.ProcessBatch(sessionId,
        [
            new () { Token = 1001, AnchorTime = 100 },
            new () { Token = 1002, AnchorTime = 200 },
            new () { Token = 1003, AnchorTime = 300 },
            new () { Token = 1004, AnchorTime = 400 },
            new () { Token = 1005, AnchorTime = 500 }
        ]);

        Assert.Equal(MatchingSessionBatchDtoStatus.Success, result.Status);
        Assert.Equal(42, result.MatchedMusicId);
    }

    [Fact]
    public async Task FindBestMatch_WithNoMatches_ReturnsPending()
    {
        var sessionId = CreateSessionId();
        var result = await _orchestrator.ProcessBatch(sessionId,
            [new () { Token = 5001, AnchorTime = 100 }]);

        Assert.Equal(MatchingSessionBatchDtoStatus.Pending, result.Status);
        Assert.Null(result.MatchedMusicId);
    }

    [Fact]
    public async Task FindBestMatch_WithNoDbCandidates_ReturnsPending()
    {
        var sessionId = CreateSessionId();
        var result = await _orchestrator.ProcessBatch(sessionId,
            [new () { Token = 9999999, AnchorTime = 100 }]);

        Assert.Equal(MatchingSessionBatchDtoStatus.Pending, result.Status);
        Assert.Null(result.MatchedMusicId);
    }

    [Fact]
    public async Task FindBestMatch_WithSingleCandidateMusic_ReturnsCandidateMusicId()
    {
        var sessionId = CreateSessionId();
        var result = await _orchestrator.ProcessBatch(sessionId,
        [
            new () { Token = 2001, AnchorTime = 100 },
            new () { Token = 2002, AnchorTime = 200 },
            new () { Token = 2003, AnchorTime = 300 },
            new () { Token = 2004, AnchorTime = 400 },
            new () { Token = 2005, AnchorTime = 500 }
        ]);

        Assert.Equal(MatchingSessionBatchDtoStatus.Success, result.Status);
        Assert.Equal(99, result.MatchedMusicId);
    }

    [Fact]
    public async Task FindBestMatch_WithMultipleMusicIds_ReturnsHighestMatchCount()
    {
        var sessionId = CreateSessionId();
        var result = await _orchestrator.ProcessBatch(sessionId,
        [
            new () { Token = 3001, AnchorTime = 100 },
            new () { Token = 3002, AnchorTime = 200 },
            new () { Token = 3003, AnchorTime = 300 },
            new () { Token = 3004, AnchorTime = 400 },
            new () { Token = 3005, AnchorTime = 500 },
            new () { Token = 3006, AnchorTime = 600 }
        ]);

        Assert.Equal(MatchingSessionBatchDtoStatus.Success, result.Status);
        Assert.Equal(10, result.MatchedMusicId);
    }

    [Fact]
    public async Task FindBestMatch_WithExactlyMinimumMatches_ReturnsCorrectMusicId()
    {
        var sessionId = CreateSessionId();
        var result = await _orchestrator.ProcessBatch(sessionId,
        [
            new () { Token = 4001, AnchorTime = 100 },
            new () { Token = 4002, AnchorTime = 200 },
            new () { Token = 4003, AnchorTime = 300 },
            new () { Token = 4004, AnchorTime = 400 },
            new () { Token = 4005, AnchorTime = 500 }
        ]);

        Assert.Equal(MatchingSessionBatchDtoStatus.Success, result.Status);
        Assert.Equal(55, result.MatchedMusicId);
    }

    [Fact]
    public async Task FindBestMatch_WithSharedFingerprintsAndCloseScores_ReturnsPending()
    {
        var sessionId = CreateSessionId();
        var result = await _orchestrator.ProcessBatch(sessionId,
        [
            new () { Token = 7101, AnchorTime = 100 },
            new () { Token = 7102, AnchorTime = 200 },
            new () { Token = 7103, AnchorTime = 300 },
            new () { Token = 7104, AnchorTime = 400 },
            new () { Token = 7105, AnchorTime = 500 },
            new () { Token = 7106, AnchorTime = 600 },
            new () { Token = 7107, AnchorTime = 700 },
            new () { Token = 7108, AnchorTime = 800 },
            new () { Token = 7109, AnchorTime = 900 },
            new () { Token = 7110, AnchorTime = 1000 },
            new () { Token = 7111, AnchorTime = 1100 },
            new () { Token = 7112, AnchorTime = 1200 }
        ]);

        Assert.Equal(MatchingSessionBatchDtoStatus.Pending, result.Status);
        Assert.Null(result.MatchedMusicId);
    }

    [Fact]
    public async Task FindBestMatch_WithSharedFingerprintsAndCloseScores_WithGoldenOverride_ReturnsBestMatch()
    {
        var sessionStore = new MatchingSessionStore(NullLogger<MatchingSessionStore>.Instance);
        var sut = CreateOrchestrator(sessionStore, new MatchingOptions
        {
            MinimumScore = 5,
            MinimumWinnerRatio = 1.5,
            GoldenMinimumScore = 10
        });

        var sessionId = sessionStore.CreateSession();
        var result = await sut.ProcessBatch(sessionId,
        [
            new () { Token = 7101, AnchorTime = 100 },
            new () { Token = 7102, AnchorTime = 200 },
            new () { Token = 7103, AnchorTime = 300 },
            new () { Token = 7104, AnchorTime = 400 },
            new () { Token = 7105, AnchorTime = 500 },
            new () { Token = 7106, AnchorTime = 600 },
            new () { Token = 7107, AnchorTime = 700 },
            new () { Token = 7108, AnchorTime = 800 },
            new () { Token = 7109, AnchorTime = 900 },
            new () { Token = 7110, AnchorTime = 1000 },
            new () { Token = 7111, AnchorTime = 1100 },
            new () { Token = 7112, AnchorTime = 1200 }
        ]);

        Assert.Equal(MatchingSessionBatchDtoStatus.Success, result.Status);
        Assert.NotNull(result.MatchedMusicId);
    }

    [Fact]
    public async Task FindBestMatch_WithSharedFingerprintsAndDominantWinner_ReturnsWinnerMusicId()
    {
        var sessionId = CreateSessionId();
        var result = await _orchestrator.ProcessBatch(sessionId,
        [
            new () { Token = 7201, AnchorTime = 100 },
            new () { Token = 7202, AnchorTime = 200 },
            new () { Token = 7203, AnchorTime = 300 },
            new () { Token = 7204, AnchorTime = 400 },
            new () { Token = 7205, AnchorTime = 500 },
            new () { Token = 7206, AnchorTime = 600 },
            new () { Token = 7207, AnchorTime = 700 },
            new () { Token = 7208, AnchorTime = 800 },
            new () { Token = 7209, AnchorTime = 900 },
            new () { Token = 7210, AnchorTime = 1000 },
            new () { Token = 7211, AnchorTime = 1100 },
            new () { Token = 7212, AnchorTime = 1200 }
        ]);

        Assert.Equal(MatchingSessionBatchDtoStatus.Success, result.Status);
        Assert.Equal(71, result.MatchedMusicId);
    }

    [Fact]
    public async Task FindBestMatch_Batch_WithNotEnoughFingerprints_ReturnsPending()
    {
        var sessionStore = new MatchingSessionStore(NullLogger<MatchingSessionStore>.Instance);
        var sut = CreateOrchestrator(sessionStore, new MatchingOptions
        {
            MinimumScore = 50,
            MinimumWinnerRatio = 1.5,
            GoldenMinimumScore = 50
        });

        var sessionId = sessionStore.CreateSession();
        var batches = new[]
        {
            new List<QueryFingerprintDto>
            {
                new () { Token = 1001, AnchorTime = 100 },
                new () { Token = 1002, AnchorTime = 200 },
                new () { Token = 1003, AnchorTime = 300 },
            },
            new List<QueryFingerprintDto>
            {
                new () { Token = 1001, AnchorTime = 100 },
                new () { Token = 1002, AnchorTime = 200 },
            },
            new List<QueryFingerprintDto>
            {
                new () { Token = 1001, AnchorTime = 100 },
                new () { Token = 1002, AnchorTime = 200 },
            },
        };

        MatchingSessionBatchDto? result = null;
        foreach (var batch in batches)
        {
            result = await sut.ProcessBatch(sessionId, batch);
        }

        Assert.Equal(MatchingSessionBatchDtoStatus.Pending, result?.Status);
        Assert.Null(result?.MatchedMusicId);
    }

    [Fact]
    public async Task FindBestMatch_Batch_WithExpiredSession_ReturnsFailed()
    {
        var sessionStore = new MatchingSessionStore(NullLogger<MatchingSessionStore>.Instance);
        var sut = CreateOrchestrator(sessionStore, DefaultOptions);
        var cleanupOptions = new MatchingSessionCleanupOptions
        {
            MaxSessionAgeSeconds = 1,
            MaxSessionAgeClosedSeconds = 5,
            CleanupIntervalSeconds = 30
        };

        var sessionId = sessionStore.CreateSession();

        await sut.ProcessBatch(sessionId, [new () { Token = 1001, AnchorTime = 100 }]);

        await Task.Delay(TimeSpan.FromSeconds(2));

        var toExpire = sessionStore.GetSessions(TimeSpan.FromSeconds(cleanupOptions.MaxSessionAgeSeconds));
        foreach (var id in toExpire)
            sessionStore.MarkSessionExpired(id);

        var result = await sut.ProcessBatch(sessionId,
        [
            new() { Token = 1001, AnchorTime = 100 },
            new () { Token = 1002, AnchorTime = 200 },
            new () { Token = 1003, AnchorTime = 300 },
            new () { Token = 1004, AnchorTime = 400 },
            new () { Token = 1005, AnchorTime = 500 },
        ]);

        Assert.True(sessionStore.IsSessionTerminal(sessionId));
        Assert.Equal(sessionId, result?.SessionId);
        Assert.Equal(MatchingSessionBatchDtoStatus.Failed, result?.Status);
    }

    [Fact]
    public async Task FindBestMatch_Batch_FindsMusicOnlyAfterFourthBatch()
    {
        var sessionStore = new MatchingSessionStore(NullLogger<MatchingSessionStore>.Instance);
        var sut = CreateOrchestrator(sessionStore, new MatchingOptions
        {
            MinimumScore = 10,
            MinimumWinnerRatio = 1.5,
            GoldenMinimumScore = 50
        });

        var sessionId = sessionStore.CreateSession();
        var batches = new[]
        {
            new List<QueryFingerprintDto>
            {
                new () { Token = 7201, AnchorTime = 100 },
                new () { Token = 7202, AnchorTime = 200 },
                new () { Token = 7203, AnchorTime = 300 },
            },
            new List<QueryFingerprintDto>
            {
                new () { Token = 7204, AnchorTime = 400 },
                new () { Token = 7205, AnchorTime = 500 },
                new () { Token = 7206, AnchorTime = 600 },
            },
            new List<QueryFingerprintDto>
            {
                new () { Token = 7207, AnchorTime = 700 },
                new () { Token = 7208, AnchorTime = 800 },
                new () { Token = 7209, AnchorTime = 900 },
            },
            new List<QueryFingerprintDto>
            {
                new () { Token = 7210, AnchorTime = 1000 },
                new () { Token = 7211, AnchorTime = 1100 },
                new () { Token = 7212, AnchorTime = 1200 },
            },
        };

        MatchingSessionBatchDto? result = null;
        for (var i = 0; i < batches.Length; i++)
        {
            result = await sut.ProcessBatch(sessionId, batches[i]);

            if (i < batches.Length - 1)
            {
                Assert.Equal(MatchingSessionBatchDtoStatus.Pending, result?.Status);
                Assert.Null(result?.MatchedMusicId);
            }
        }

        Assert.Equal(MatchingSessionBatchDtoStatus.Success, result?.Status);
        Assert.Equal(71, result?.MatchedMusicId);
    }
}
