namespace Dto.Query;

public enum MatchingSessionBatchDtoStatus
{
    Pending, // Waiting for the next batch to be processed
    Success, // Found a match
    Failed // No match found, too long processing time, or an error occurred
}
