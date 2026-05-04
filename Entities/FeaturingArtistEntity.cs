using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Entities;

[PrimaryKey(nameof(MusicId), nameof(ArtistId))]
public class FeaturingArtistEntity
{
    [ForeignKey(nameof(Music))]
    public int MusicId { get; set; }
    public MusicEntity Music { get; set; }

    [ForeignKey(nameof(Artist))]
    public int ArtistId { get; set; }
    public ArtistEntity Artist { get; set; }
}