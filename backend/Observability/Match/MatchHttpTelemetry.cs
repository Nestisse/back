using Dto.Music;
using Shared.Observability.Match;

namespace backend.Observability.Match;

public sealed class MatchHttpTelemetry
{
    public void RecordNotFound() =>
        MatchingTelemetry.RecordRequest(MatchOutcomes.HttpNotFound);

    public void RecordSuccess() =>
        MatchingTelemetry.RecordRequest(MatchOutcomes.HttpSuccess);

    public void RecordOrphanMatch() =>
        MatchingTelemetry.RecordRequest(MatchOutcomes.HttpOrphanMatch);

    public void RecordError() =>
        MatchingTelemetry.RecordRequest(MatchOutcomes.HttpError);

    public async Task<MusicDto?> LoadResultMusicAsync(int musicId, Func<Task<MusicDto?>> load)
    {
        using var phase = MatchingTelemetry.TrackPhase(MatchPhases.LoadResultMusic);
        phase.Activity?.SetTag("match.music_id", musicId);

        var music = await load();

        phase.Activity?.SetTag("match.result_found", music != null);
        phase.SetOutcome(music != null ? MatchOutcomes.PhaseOk : MatchOutcomes.PhaseNotFound);
        return music;
    }
}
