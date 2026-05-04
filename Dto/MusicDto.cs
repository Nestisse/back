using System.ComponentModel.DataAnnotations;

namespace Dto;

public class MusicDto
{
    public int Id { get; set; }

    [Required]
    public string Title { get; set; }

    public List<ArtistDto> FeaturingArtists { get; set; } = new List<ArtistDto>();

    [Required]
    public AlbumDto Album { get; set; }
}
