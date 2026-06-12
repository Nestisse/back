using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Shared.Observability.Match;
using Shared.Session;

namespace Services.Matching;

public sealed class MatchRuleEvaluator
{
    private readonly ILogger<MatchRuleEvaluator> _logger;
    private readonly int _minimumScore;
    private readonly double _minimumWinnerRatio;
    private readonly int _goldenMinimumScore;

    public MatchRuleEvaluator(ILogger<MatchRuleEvaluator> logger, IOptions<MatchingOptions> options)
    {
        _logger = logger;
        var value = options.Value;
        _minimumScore = value.MinimumScore;
        _minimumWinnerRatio = value.MinimumWinnerRatio;
        _goldenMinimumScore = value.GoldenMinimumScore;
    }

    public MatchEvaluation Evaluate(MatchingSession session)
    {
        var bestMusicId = session.GetBestMusicId();
        if (bestMusicId == null)
            return new MatchEvaluation(null, RuleOutcomes.NoScore);

        var (bestScore, runnerUpScore) = session.GetBestAndRunnerUpScores();

        _logger.LogInformation(
            "Session {SessionId} - Best match: MusicId={MusicId}, Score={Score}, RunnerUpScore={RunnerUpScore}",
            session.SessionId, bestMusicId, bestScore, runnerUpScore);

        if (bestScore < _minimumScore)
        {
            _logger.LogInformation(
                "Session {SessionId} - Score {Score} below minimum threshold {Minimum}, accumulating.",
                session.SessionId, bestScore, _minimumScore);
            return new MatchEvaluation(null, RuleOutcomes.Accumulating);
        }

        if (runnerUpScore is > 0)
        {
            var ratio = (double)bestScore / runnerUpScore.Value;
            _logger.LogInformation("Session {SessionId} - Winner vs runner-up ratio: {Ratio:F2}", session.SessionId, ratio);

            if (ratio >= _minimumWinnerRatio)
            {
                session.MarkMatched();
                return new MatchEvaluation(bestMusicId, RuleOutcomes.Found);
            }

            if (bestScore >= _goldenMinimumScore)
            {
                _logger.LogInformation(
                    "Session {SessionId} - Golden match: score {Score} >= {GoldenMinimumScore} despite ratio {Ratio:F2}.",
                    session.SessionId, bestScore, _goldenMinimumScore, ratio);
                session.MarkMatched();
                return new MatchEvaluation(bestMusicId, RuleOutcomes.GoldenMatch);
            }

            _logger.LogInformation(
                "Session {SessionId} - Ambiguous match: ratio {Ratio:F2} too low and score below golden threshold, accumulating.",
                session.SessionId, ratio);
            return new MatchEvaluation(null, RuleOutcomes.BelowMinRatio);
        }

        session.MarkMatched();
        return new MatchEvaluation(bestMusicId, RuleOutcomes.Found);
    }
}
