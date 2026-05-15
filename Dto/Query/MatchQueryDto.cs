using System.ComponentModel.DataAnnotations;

namespace Dto.Query;

public class MatchQueryDto
{
    [Required]
    [MinLength(1)]
    public required List<QueryFingerprintDto> Fingerprints { get; set; }
}
