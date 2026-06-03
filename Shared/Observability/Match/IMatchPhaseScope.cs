using System.Diagnostics;

namespace Shared.Observability.Match;

public interface IMatchPhaseScope : IDisposable
{
    Activity? Activity { get; }

    void SetOutcome(string outcome);
}
