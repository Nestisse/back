using Shared;
using Shared.Observability.Match;
using Dto.Query;
using Entities;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Services;

public class MatchingService : IMatcher<MatchQueryDto>
{
    private readonly IFingerprintsRepository<FingerprintEntity> _fingerprintsRepository;
    private readonly ILogger<MatchingService> _logger;
    private readonly IMatchTelemetry _telemetry;
    private readonly int _minimumScore;
    private readonly double _minimumWinnerRatio;
    private readonly int _goldenMinimumScore;
    private readonly Dictionary<int, int> _offsetBinCount = new();
    private readonly Dictionary<int, int> _offsetCount = new();

    public MatchingService(
        IFingerprintsRepository<FingerprintEntity> fingerprintsRepository,
        ILogger<MatchingService> logger,
        IMatchTelemetry telemetry,
        IOptions<MatchingOptions> options)
    {
        _fingerprintsRepository = fingerprintsRepository;
        _logger = logger;
        _telemetry = telemetry;
        var value = options.Value;
        _minimumScore = value.MinimumScore;
        _minimumWinnerRatio = value.MinimumWinnerRatio;
        _goldenMinimumScore = value.GoldenMinimumScore;
    }

    public async Task<int?> FindBestMatch(MatchQueryDto query)
    {
        using var findPhase = _telemetry.TrackPhase(MatchPhases.Find);

        if (query.Fingerprints.Count == 0)
        {
            _logger.LogWarning("Empty query fingerprints.");
            _telemetry.CompleteFind(findPhase, RuleOutcomes.EmptyQuery);
            return null;
        }

        _logger.LogInformation("Start matching - query fingerprints: {FingerprintCount}", query.Fingerprints.Count);

        long[] queryHashes = CollectDistinctTokens(query.Fingerprints);
        if (queryHashes.Length == 0)
        {
            _logger.LogWarning("No distinct query tokens.");
            _telemetry?.CompleteFind(findPhase, RuleOutcomes.EmptyQuery);
            return null;
        }

        findPhase.Activity?.SetTag("match.query_fingerprint_count", queryHashes.Length);

        List<FingerprintEntity> dbFingerprints;
        using (var sqlPhase = _telemetry.TrackPhase(MatchPhases.LoadDbFingerprints))
        {
            dbFingerprints = await _fingerprintsRepository.GetMatches(queryHashes);
            sqlPhase.Activity?.SetTag("match.db_candidate_count", dbFingerprints.Count);
        }

        _logger.LogInformation("Candidate DB fingerprints: {FingerprintCount}", dbFingerprints.Count);
        if (dbFingerprints.Count == 0)
        {
            _logger.LogWarning("No candidate DB fingerprints found.");
            _telemetry.CompleteFind(findPhase, RuleOutcomes.NoCandidates);
            return null;
        }

        (int? result, string outcome) = FindBestMatchVoteBased(dbFingerprints, query.Fingerprints);
        _telemetry.CompleteFind(findPhase, outcome, result);
        return result;
    }

    private static long[] CollectDistinctTokens(List<QueryFingerprintDto> queryFingerprints)
    {
        var seen = new HashSet<long>();
        var hashes = new List<long>(queryFingerprints.Count);
        foreach (var fp in queryFingerprints)
        {
            if (seen.Add(fp.Token))
            {
                hashes.Add(fp.Token);
            }
        }

        return hashes.ToArray();
    }

    private (int? MusicId, string Outcome) FindBestMatchVoteBased(
        List<FingerprintEntity> dbFingerprints,
        List<QueryFingerprintDto> queryFingerprints)
    {
        var bestMusicId = (int?)null;
        var bestScore = 0;
        var runnerUpScore = 0;
        var byMusic = dbFingerprints.ToLookup(fp => fp.MusicId);

        using (var scorePhase = _telemetry.TrackPhase(MatchPhases.ScoreCandidates))
        {
            foreach (var group in byMusic)
            {
                var score = ScoreMatchVoteBased(group, queryFingerprints);

                if (score > bestScore)
                {
                    runnerUpScore = bestScore;
                    bestScore = score;
                    bestMusicId = group.Key;
                }
                else if (score > runnerUpScore)
                {
                    runnerUpScore = score;
                }
            }

            scorePhase.Activity?.SetTag("match.best_score", bestScore);
            scorePhase.Activity?.SetTag("match.runner_up_score", runnerUpScore);
        }

        using var rulesPhase = _telemetry.TrackPhase(MatchPhases.ApplyRules);
        rulesPhase.Activity?.SetTag("match.best_score", bestScore);
        rulesPhase.Activity?.SetTag("match.runner_up_score", runnerUpScore);

        _logger.LogInformation("Best match: MusicId={MusicId}, Score={Score}, RunnerUpScore={RunnerUpScore}",
            bestMusicId, bestScore, runnerUpScore);

        if (bestScore == 0)
        {
            rulesPhase.SetOutcome(RuleOutcomes.NoScore);
            return (null, RuleOutcomes.NoScore);
        }

        if (bestScore < _minimumScore)
        {
            _logger.LogWarning("Rejected: score {Score} < {MinimumScore}", bestScore, _minimumScore);
            rulesPhase.SetOutcome(RuleOutcomes.BelowMinScore);
            return (null, RuleOutcomes.BelowMinScore);
        }

        if (runnerUpScore <= 0)
        {
            _logger.LogInformation("No runner-up candidate; score threshold already satisfied.");
            rulesPhase.SetOutcome(RuleOutcomes.Found);
            return (bestMusicId, RuleOutcomes.Found);
        }

        var ratio = (double)bestScore / runnerUpScore;
        rulesPhase.Activity?.SetTag("match.winner_ratio", ratio);
        _logger.LogInformation("Winner vs runner-up ratio: {Ratio:F2}", ratio);

        if (ratio < _minimumWinnerRatio)
        {
            if (bestScore >= _goldenMinimumScore)
            {
                _logger.LogInformation(
                    "Golden match: best score {BestScore} >= {GoldenMinimumScore}; accepting best despite ratio {Ratio:F2} < {MinimumWinnerRatio}.",
                    bestScore,
                    _goldenMinimumScore,
                    ratio,
                    _minimumWinnerRatio);
                rulesPhase.SetOutcome(RuleOutcomes.GoldenMatch);
                return (bestMusicId, RuleOutcomes.GoldenMatch);
            }

            _logger.LogWarning("Rejected: ratio {Ratio:F2} < {MinimumWinnerRatio}",
                ratio, _minimumWinnerRatio);
            rulesPhase.SetOutcome(RuleOutcomes.BelowMinRatio);
            return (null, RuleOutcomes.BelowMinRatio);
        }

        rulesPhase.SetOutcome(RuleOutcomes.Found);
        return (bestMusicId, RuleOutcomes.Found);
    }

    private int ScoreMatchVoteBased(IEnumerable<FingerprintEntity> reference, List<QueryFingerprintDto> query)
    {
        var referenceList = reference as IList<FingerprintEntity> ?? reference.ToList();
        if (referenceList.Count == 0 || query.Count == 0)
            return 0;

        var index = new Dictionary<long, List<int>>(capacity: referenceList.Count);
        foreach (var fp in referenceList)
        {
            if (!index.TryGetValue(fp.Token, out var times))
            {
                times = new List<int>();
                index[fp.Token] = times;
            }
            times.Add(fp.AnchorTime);
        }

        var tooCommon = Math.Max(200, referenceList.Count / 150);
        foreach (var kv in index)
        {
            if (kv.Value.Count > tooCommon)
            {
                kv.Value.Clear();
            }
        }

        _offsetBinCount.Clear();
        var bestBinVotes = 0;
        var bestBin = 0;
        const int offsetQuantization = 2;

        foreach (var fpq in query)
        {
            if (!index.TryGetValue(fpq.Token, out var times) || times.Count == 0)
                continue;

            for (var i = 0; i < times.Count; i++)
            {
                var off = times[i] - fpq.AnchorTime;
                var bin = off / offsetQuantization;

                _offsetBinCount.TryGetValue(bin, out var c);
                c++;
                _offsetBinCount[bin] = c;

                if (c > bestBinVotes)
                {
                    bestBinVotes = c;
                    bestBin = bin;
                }
            }
        }

        if (bestBinVotes == 0)
            return 0;

        _offsetCount.Clear();
        var bestExact = 0;
        foreach (var fpq in query)
        {
            if (!index.TryGetValue(fpq.Token, out var times) || times.Count == 0)
                continue;

            for (var i = 0; i < times.Count; i++)
            {
                var off = times[i] - fpq.AnchorTime;
                var bin = off / offsetQuantization;
                if (Math.Abs(bin - bestBin) > 1)
                    continue;

                _offsetCount.TryGetValue(off, out var c);
                c++;
                _offsetCount[off] = c;

                if (c > bestExact)
                    bestExact = c;
            }
        }

        return bestExact;
    }
}
