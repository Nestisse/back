using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Entities;

[Index(nameof(ArtistId), nameof(Title), IsUnique = true)]
public class AlbumEntity
{
    public int Id { get; set; }

    [Required]
    [StringLength(160, MinimumLength = 1)]
    [Column(TypeName = "citext")]
    public string Title { get; set; } = string.Empty;

    [ForeignKey(nameof(Artist))]
    public int ArtistId { get; set; }

    [StringLength(2048)]
    public string CoverImageUrl { get; set; } = string.Empty;

    [Range(1800, 3000)]
    public int ReleaseYear { get; set; }

    [InverseProperty(nameof(ArtistEntity.Albums))]
    [DeleteBehavior(DeleteBehavior.Cascade)]
    public ArtistEntity? Artist { get; set; }

    [InverseProperty(nameof(MusicEntity.Album))]
    public List<MusicEntity> Musics { get; set; } = new();
}
