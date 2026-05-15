using System.ComponentModel.DataAnnotations;

namespace Dto.Query;

public class QueryFingerprintDto
{
    [Range(typeof(long), "0", "4294967295")]
    public long Token { get; set; }

    [Range(0, int.MaxValue)]
    public int AnchorTime { get; set; }
}
