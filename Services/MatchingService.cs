using Shared;
using Shared.Observability.Match;
using Dto.Query;
using Entities;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Configuration;

namespace Services;

public class MatchingService : IMatcher<MatchQueryDto>
{
    // the music with most matches must have at least 5 matches, to be accepted.
    private const int DefaultMinimumScore = 5;

    // the music with most matches must have at least 1.5x more matches than the second best, to be accepted.
    private const double DefaultMinimumWinnerRatio = 1.5;

    // If the best score is at least this value, accept it even if the winner ratio is not satisfied.
    private const int DefaultGoldenMinimumScore = 50;

    private readonly IFingerprintsRepository<FingerprintEntity> _fingerprintsRepository;
    private readonly ILogger<MatchingService> _logger;
    private readonly IMatchTelemetry? _telemetry;
    private readonly int _minimumScore;
    private readonly double _minimumWinnerRatio;
    private readonly int _goldenMinimumScore;

    public MatchingService(
        IFingerprintsRepository<FingerprintEntity> fingerprintsRepository,
        ILogger<MatchingService> logger,
        IMatchTelemetry? telemetry = null,
        IConfiguration? configuration = null)
    {
        _fingerprintsRepository = fingerprintsRepository;
        _logger = logger;
        _telemetry = telemetry;
        var section = configuration?.GetSection("Matching");
        _minimumScore = section?.GetValue<int?>("MinimumScore") ?? DefaultMinimumScore;
        _minimumWinnerRatio = section?.GetValue<double?>("MinimumWinnerRatio") ?? DefaultMinimumWinnerRatio;
        _goldenMinimumScore = section?.GetValue<int?>("GoldenMinimumScore") ?? DefaultGoldenMinimumScore;
    }

    public async Task<int?> FindBestMatch(MatchQueryDto query)
    {
        using var findPhase = _telemetry?.TrackPhase(MatchPhases.Find);

        _logger.LogInformation("Start matching - query fingerprints: {FingerprintCount}", query.Fingerprints.Count);
        if (query.Fingerprints == null || query.Fingerprints.Count == 0)
        {
            _logger.LogWarning("Empty query fingerprints.");
            _telemetry?.CompleteFind(findPhase, MatchOutcomes.EmptyQuery);
            return null;
        }

        List<long> queryHashes = query.Fingerprints.Select(f => f.Token).ToList();
        findPhase?.Activity?.SetTag("match.query_fingerprint_count", queryHashes.Count);

        List<FingerprintEntity> dbFingerprints;
        using (var sqlPhase = _telemetry?.TrackPhase(MatchPhases.LoadDbFingerprints))
        {
            dbFingerprints = await _fingerprintsRepository.GetMatches(queryHashes);
            sqlPhase?.Activity?.SetTag("match.db_candidate_count", dbFingerprints.Count);
        }

        _logger.LogInformation("Candidate DB fingerprints: {FingerprintCount}", dbFingerprints.Count);
        if (dbFingerprints.Count == 0)
        {
            _logger.LogWarning("No candidate DB fingerprints found.");
            _telemetry?.CompleteFind(findPhase, MatchOutcomes.NoCandidates);
            return null;
        }

        (int? result, string outcome) = FindBestMatchVoteBased(dbFingerprints, query.Fingerprints);
        _telemetry?.CompleteFind(findPhase, outcome, result);
        return result;
    }

    private (int? MusicId, string Outcome) FindBestMatchVoteBased(
        List<FingerprintEntity> dbFingerprints,
        List<QueryFingerprintDto> queryFingerprints)
    {
        var bestMusicId = (int?)null;
        var bestScore = 0;
        var runnerUpScore = 0;

        using (var scorePhase = _telemetry?.TrackPhase(MatchPhases.ScoreCandidates))
        {
            foreach (var group in dbFingerprints.GroupBy(fp => fp.MusicId))
            {
                var refFingerprints = group.ToList();
                var score = ScoreMatchVoteBased(refFingerprints, queryFingerprints);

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

            scorePhase?.Activity?.SetTag("match.best_score", bestScore);
            scorePhase?.Activity?.SetTag("match.runner_up_score", runnerUpScore);
        }

        using var rulesPhase = _telemetry?.TrackPhase(MatchPhases.ApplyRules);
        rulesPhase?.Activity?.SetTag("match.best_score", bestScore);
        rulesPhase?.Activity?.SetTag("match.runner_up_score", runnerUpScore);

        _logger.LogInformation("Best match: MusicId={MusicId}, Score={Score}, RunnerUpScore={RunnerUpScore}",
            bestMusicId, bestScore, runnerUpScore);

        if (bestScore == 0)
        {
            rulesPhase?.SetOutcome(MatchOutcomes.NoScore);
            return (null, MatchOutcomes.NoScore);
        }

        if (bestScore < _minimumScore)
        {
            _logger.LogWarning("Rejected: score {Score} < {MinimumScore}", bestScore, _minimumScore);
            rulesPhase?.SetOutcome(MatchOutcomes.BelowMinScore);
            return (null, MatchOutcomes.BelowMinScore);
        }

        if (runnerUpScore <= 0)
        {
            _logger.LogInformation("No runner-up candidate; score threshold already satisfied.");
            rulesPhase?.SetOutcome(MatchOutcomes.Found);
            return (bestMusicId, MatchOutcomes.Found);
        }

        var ratio = (double)bestScore / runnerUpScore;
        rulesPhase?.Activity?.SetTag("match.winner_ratio", ratio);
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
                rulesPhase?.SetOutcome(MatchOutcomes.GoldenMatch);
                return (bestMusicId, MatchOutcomes.GoldenMatch);
            }

            _logger.LogWarning("Rejected: ratio {Ratio:F2} < {MinimumWinnerRatio}",
                ratio, _minimumWinnerRatio);
            rulesPhase?.SetOutcome(MatchOutcomes.BelowMinRatio);
            return (null, MatchOutcomes.BelowMinRatio);
        }

        rulesPhase?.SetOutcome(MatchOutcomes.Found);
        return (bestMusicId, MatchOutcomes.Found);
    }

    private static int ScoreMatchVoteBased(List<FingerprintEntity> reference, List<QueryFingerprintDto> query)
    {
        if (reference.Count == 0 || query.Count == 0)
            return 0;

        // Build inverted index: token -> anchor times in reference.
        var index = new Dictionary<long, List<int>>(capacity: reference.Count);
        foreach (var fp in reference)
        {
            if (!index.TryGetValue(fp.Token, out var times))
            {
                times = new List<int>();
                index[fp.Token] = times;
            }
            times.Add(fp.AnchorTime);
        }

        // Remove very common tokens ("audio stop words") that create false positives.
        var tooCommon = Math.Max(200, reference.Count / 150);
        foreach (var kv in index)
        {
            if (kv.Value.Count > tooCommon)
            {
                kv.Value.Clear();
            }
        }

        var offsetBinCount = new Dictionary<int, int>(capacity: query.Count);
        var bestBinVotes = 0;
        var bestBin = 0;
        const int offsetQuantization = 2;

        // First pass: coarse vote on quantized offsets.
        foreach (var fpq in query)
        {
            if (!index.TryGetValue(fpq.Token, out var times) || times.Count == 0)
                continue;

            var maxUse = times.Count > 120 ? 12 : 28;
            var limit = Math.Min(times.Count, maxUse);

            for (var i = 0; i < limit; i++)
            {
                var off = times[i] - fpq.AnchorTime;
                var bin = off / offsetQuantization;

                offsetBinCount.TryGetValue(bin, out var c);
                c++;
                offsetBinCount[bin] = c;

                if (c > bestBinVotes)
                {
                    bestBinVotes = c;
                    bestBin = bin;
                }
            }
        }

        if (bestBinVotes == 0)
            return 0;

        // Second pass: exact offsets near the best coarse alignment.
        var bestExact = 0;
        var offsetCount = new Dictionary<int, int>(capacity: query.Count);
        foreach (var fpq in query)
        {
            if (!index.TryGetValue(fpq.Token, out var times) || times.Count == 0)
                continue;

            var maxUse = times.Count > 120 ? 12 : 28;
            var limit = Math.Min(times.Count, maxUse);

            for (var i = 0; i < limit; i++)
            {
                var off = times[i] - fpq.AnchorTime;
                var bin = off / offsetQuantization;
                if (Math.Abs(bin - bestBin) > 1)
                    continue;

                offsetCount.TryGetValue(off, out var c);
                c++;
                offsetCount[off] = c;

                if (c > bestExact)
                    bestExact = c;
            }
        }

        return bestExact;
    }
}
