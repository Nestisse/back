namespace Shared.Session;

public class MatchingSession
{
    public Guid SessionId { get; init; }
    public DateTime CreatedAt { get; init; }
    public DateTime? EndedAt { get; set; }
    public Dictionary<int, int> Histogram { get; init; } = [];
    public SessionStatus Status { get; set; } = SessionStatus.Pending;

    public MatchingSession()
    {
        SessionId = Guid.NewGuid();
        CreatedAt = DateTime.UtcNow;
    }

    public void AddScore(int musicId, int score)
    {
        Histogram.TryGetValue(musicId, out var count);
        Histogram[musicId] = count + score;
    }

    public void AddScores(Dictionary<int, int> scores)
    {
        foreach (var kvp in scores)
        {
            AddScore(kvp.Key, kvp.Value);
        }
    }

    public int GetTotalScore() => Histogram.Values.Sum();

    public int? GetBestMusicId() =>
        GetTotalScore() > 0
            ? Histogram.OrderByDescending(x => x.Value).First().Key
            : null;

    public (int BestScore, int? RunnerUpScore) GetBestAndRunnerUpScores()
    {
        if (GetTotalScore() == 0)
            return (0, null);

        var orderedScores = Histogram
            .OrderByDescending(x => x.Value)
            .ToList();

        var bestScore = orderedScores[0].Value;
        int? runnerUpScore = orderedScores.Count > 1 ? orderedScores[1].Value : null;
        return (bestScore, runnerUpScore);
    }

    public void MarkMatched()
    {
        Status = SessionStatus.Matched;
        EndedAt = DateTime.UtcNow;
    }

    public void MarkCancelled()
    {
        Status = SessionStatus.Cancelled;
        EndedAt = DateTime.UtcNow;
    }

    public void MarkExpired()
    {
        Status = SessionStatus.Expired;
        EndedAt = DateTime.UtcNow;
    }
}
