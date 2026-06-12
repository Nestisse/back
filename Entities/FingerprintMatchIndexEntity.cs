using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Entities;

[PrimaryKey(nameof(MusicId), nameof(Token), nameof(AnchorTime))]
public class FingerprintMatchIndexEntity
{
    [Range(1, long.MaxValue)]
    public long Token { get; set; }

    [Range(0, int.MaxValue)]
    public int AnchorTime { get; set; }

    [ForeignKey(nameof(Music))]
    public int MusicId { get; set; }

    [DeleteBehavior(DeleteBehavior.Cascade)]
    public MusicEntity? Music { get; set; }
}
