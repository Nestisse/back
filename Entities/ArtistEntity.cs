using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Entities;

[Index(nameof(Name), IsUnique = true)]
public class ArtistEntity
{
    public int Id { get; set; }

    [Required]
    [StringLength(120, MinimumLength = 1)]
    [Column(TypeName = "citext")]
    public string Name { get; set; } = string.Empty;

    [InverseProperty(nameof(AlbumEntity.Artist))]
    public List<AlbumEntity> Albums { get; set; } = new();

    [InverseProperty(nameof(MusicEntity.FeaturingArtists))]
    public List<MusicEntity> FeaturedOnMusics { get; set; } = new();
}
