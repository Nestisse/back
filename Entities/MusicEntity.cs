using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Entities;

[Index(nameof(AlbumId), nameof(Title), IsUnique = true)]
public class MusicEntity
{
    public int Id { get; set; }

    [Required]
    [StringLength(200, MinimumLength = 1)]
    [Column(TypeName = "citext")]
    public string Title { get; set; } = string.Empty;

    [Range(1, 36000)]
    public int Duration { get; set; }

    [ForeignKey(nameof(Album))]
    public int AlbumId { get; set; }

    [InverseProperty(nameof(AlbumEntity.Musics))]
    [DeleteBehavior(DeleteBehavior.Cascade)]
    public AlbumEntity? Album { get; set; }

    public List<ArtistEntity> FeaturingArtists { get; set; } = new();
}
