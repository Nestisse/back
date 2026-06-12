using Dto.Query;

namespace Services.Matching;

public interface IBatchMatchingService
{
    Task<MatchingSessionBatchDto> ProcessBatch(Guid sessionId, IReadOnlyList<QueryFingerprintDto> fingerprints);
}
