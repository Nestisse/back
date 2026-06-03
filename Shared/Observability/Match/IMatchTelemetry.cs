namespace Shared.Observability.Match;

public interface IMatchTelemetry
{
    IMatchPhaseScope TrackPhase(string phase);

    void CompleteFind(IMatchPhaseScope? findPhase, string outcome, int? musicId = null);

    void RecordRequest(string httpOutcome);
}
