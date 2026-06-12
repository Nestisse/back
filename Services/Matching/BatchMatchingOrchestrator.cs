using Dto.Query;
using Entities;
using Microsoft.Extensions.Logging;
using Shared;
using Shared.Observability.Match;
using Shared.Session;

namespace Services.Matching;

public sealed class BatchMatchingOrchestrator : IBatchMatchingService
{
    private readonly IFingerprintsRepository<FingerprintEntity> _fingerprintsRepository;
    private readonly ISessionStore _sessionStore;
    private readonly VoteBasedMatcher _voteBasedMatcher;
    private readonly MatchRuleEvaluator _ruleEvaluator;
    private readonly IMatchTelemetry _telemetry;
    private readonly ILogger<BatchMatchingOrchestrator> _logger;

    public BatchMatchingOrchestrator(
        IFingerprintsRepository<FingerprintEntity> fingerprintsRepository,
        ISessionStore sessionStore,
        VoteBasedMatcher voteBasedMatcher,
        MatchRuleEvaluator ruleEvaluator,
        IMatchTelemetry telemetry,
        ILogger<BatchMatchingOrchestrator> logger)
    {
        _fingerprintsRepository = fingerprintsRepository;
        _sessionStore = sessionStore;
        _voteBasedMatcher = voteBasedMatcher;
        _ruleEvaluator = ruleEvaluator;
        _telemetry = telemetry;
        _logger = logger;
    }

    public async Task<MatchingSessionBatchDto> ProcessBatch(
        Guid sessionId,
        IReadOnlyList<QueryFingerprintDto> fingerprints)
    {
        using var findPhase = _telemetry.TrackPhase(MatchPhases.Find);

        if (_sessionStore.IsSessionTerminal(sessionId))
        {
            _logger.LogWarning("Session {SessionId} is no longer active.", sessionId);
            _telemetry.CompleteFind(findPhase, RuleOutcomes.SessionClosed);
            return FailedResponse(sessionId);
        }

        if (fingerprints.Count == 0)
        {
            _logger.LogWarning("Empty query fingerprints.");
            _telemetry.CompleteFind(findPhase, RuleOutcomes.EmptyQuery);
            return PendingResponse(sessionId);
        }

        _logger.LogInformation("Start matching - query fingerprints: {FingerprintCount}", fingerprints.Count);

        long[] distinctTokens = CollectDistinctTokens(fingerprints);
        if (distinctTokens.Length == 0)
        {
            _logger.LogWarning("No distinct query tokens.");
            _telemetry.CompleteFind(findPhase, RuleOutcomes.EmptyQuery);
            return PendingResponse(sessionId);
        }

        findPhase.Activity?.SetTag("match.query_fingerprint_count", distinctTokens.Length);

        List<FingerprintEntity> dbFingerprints;
        using (var sqlPhase = _telemetry.TrackPhase(MatchPhases.LoadDbFingerprints))
        {
            dbFingerprints = await _fingerprintsRepository.GetMatches(distinctTokens);
            sqlPhase.Activity?.SetTag("match.db_candidate_count", dbFingerprints.Count);
        }

        _logger.LogInformation("Candidate DB fingerprints: {FingerprintCount}", dbFingerprints.Count);
        if (dbFingerprints.Count == 0)
        {
            _logger.LogWarning("No candidate DB fingerprints found for this batch.");
            _telemetry.CompleteFind(findPhase, RuleOutcomes.NoCandidates);
            return PendingResponse(sessionId);
        }

        var batchScores = _voteBasedMatcher.ScoreByMusicId(dbFingerprints, fingerprints);

        MatchEvaluation? evaluation;
        using (var scorePhase = _telemetry.TrackPhase(MatchPhases.ScoreCandidates))
        {
            evaluation = _sessionStore.TryWithPendingSession(sessionId, session =>
            {
                session.AddScores(batchScores);
                scorePhase.Activity?.SetTag("match.session_total", session.GetTotalScore());
                return _ruleEvaluator.Evaluate(session);
            });
        }

        if (evaluation == null)
        {
            _telemetry.CompleteFind(findPhase, RuleOutcomes.SessionClosed);
            return FailedResponse(sessionId);
        }

        using (var rulesPhase = _telemetry.TrackPhase(MatchPhases.ApplyRules))
        {
            rulesPhase.SetOutcome(evaluation.Outcome);
        }

        _telemetry.CompleteFind(findPhase, evaluation.Outcome, evaluation.MatchedMusicId);

        if (evaluation.MatchedMusicId == null)
            return PendingResponse(sessionId);

        return new MatchingSessionBatchDto
        {
            SessionId = sessionId,
            Status = MatchingSessionBatchDtoStatus.Success,
            MatchedMusicId = evaluation.MatchedMusicId
        };
    }

    private static MatchingSessionBatchDto PendingResponse(Guid sessionId) =>
        new()
        {
            SessionId = sessionId,
            Status = MatchingSessionBatchDtoStatus.Pending
        };

    private static MatchingSessionBatchDto FailedResponse(Guid sessionId) =>
        new()
        {
            SessionId = sessionId,
            Status = MatchingSessionBatchDtoStatus.Failed
        };

    private static long[] CollectDistinctTokens(IReadOnlyList<QueryFingerprintDto> queryFingerprints)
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
}
