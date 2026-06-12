using System.Text.Json.Serialization;
using Dto.Music;

namespace Dto.Query;

public class MatchingSessionBatchDto
{
    public required Guid SessionId { get; set; }
    public required MatchingSessionBatchDtoStatus Status { get; set; }
    public MusicDto? Music { get; set; }

    [JsonIgnore]
    public int? MatchedMusicId { get; set; }
}
