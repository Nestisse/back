using Microsoft.EntityFrameworkCore;

namespace Entities;


[Index(nameof(Token))]
public class FingerprintEntity
{
    public long Token { get; set; }
    public int AnchorTime { get; set; }
    public int MusicId { get; set; }
}
