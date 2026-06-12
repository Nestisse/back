using Dto.Query;
using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Services;
using Services.Matching;
using Shared.Observability.Match;
using Shared.Session;
using StubEntities;

namespace Tests;

public class BlacklistedTokenFilterTests
{
    private static readonly MatchingOptions TestOptions = new()
    {
        MinimumScore = 5,
        MinimumWinnerRatio = 1.5,
        GoldenMinimumScore = 50,
    };

    private static string GetCsvPath() =>
        Path.Combine(AppContext.BaseDirectory, "TestData", "fingerprints", "matching_dataset.csv");

    [Fact]
    public async Task GetMatches_ExcludesBlacklistedTokens()
    {
        var blacklist = new StubBlacklistedTokenRepository();
        blacklist.BlacklistToken(1001L);
        var repository = new StubFingerprintRepository(GetCsvPath(), blacklist);

        var matches = await repository.GetMatches([1001L, 1002L]);

        matches.Should().NotBeEmpty();
        matches.Should().OnlyContain(f => f.Token != 1001L);
        matches.Should().Contain(f => f.Token == 1002L);
    }

    [Fact]
    public async Task FindBestMatch_UsesMatchIndexOnly()
    {
        var blacklist = new StubBlacklistedTokenRepository();
        blacklist.BlacklistToken(5001L);
        var repository = new StubFingerprintRepository(GetCsvPath(), blacklist);
        var sessionStore = new MatchingSessionStore(NullLogger<MatchingSessionStore>.Instance);
        var sut = new BatchMatchingOrchestrator(
            repository,
            sessionStore,
            new VoteBasedMatcher(),
            new MatchRuleEvaluator(
                NullLogger<MatchRuleEvaluator>.Instance,
                Options.Create(TestOptions)),
            new NullMatchTelemetry(),
            NullLogger<BatchMatchingOrchestrator>.Instance);

        var sessionId = sessionStore.CreateSession();
        var result = await sut.ProcessBatch(sessionId,
        [
            new QueryFingerprintDto { Token = 1001, AnchorTime = 100 },
            new QueryFingerprintDto { Token = 1002, AnchorTime = 200 },
            new QueryFingerprintDto { Token = 1003, AnchorTime = 300 },
            new QueryFingerprintDto { Token = 1004, AnchorTime = 400 },
            new QueryFingerprintDto { Token = 1005, AnchorTime = 500 },
        ]);

        result.MatchedMusicId.Should().Be(42);
    }
}
