using System.ComponentModel.DataAnnotations;

namespace Dto.Query;

public class MatchQueryDto
{
    public Guid? SessionId { get; set; }

    [Required]
    [MinLength(1)]
    public required List<QueryFingerprintDto> Fingerprints { get; set; }
}
