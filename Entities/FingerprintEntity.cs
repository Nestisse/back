using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Entities;


[Index(nameof(Token))]
[PrimaryKey(nameof(MusicId), nameof(Token), nameof(AnchorTime))]
public class FingerprintEntity
{
    [Range(1, long.MaxValue)]
    public long Token { get; set; }

    [Range(0, int.MaxValue)]
    public int AnchorTime { get; set; }

    [ForeignKey(nameof(Music))]
    public int MusicId { get; set; }

    public MusicEntity? Music { get; set; }
}
