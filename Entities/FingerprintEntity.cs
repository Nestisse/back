using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Entities;

[PrimaryKey(nameof(Token), nameof(AnchorTime), nameof(MusicId))]
[Index(nameof(Token))]
public class FingerprintEntity
{
    public UInt32 Token { get; set; }
    public int AnchorTime { get; set; }
    public int MusicId { get; set; }

    [ForeignKey(nameof(MusicId))]
    public MusicEntity Music { get; set; }
}