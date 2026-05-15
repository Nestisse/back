using System.ComponentModel.DataAnnotations;

namespace Dto.Music.Requests;

public class MusicCreateRequest
{
    [Required]
    [MinLength(1)]
    public required string Title { get; set; }

    [Range(1, 36000)]
    public int Duration { get; set; }

    [Required]
    public required AlbumCreateRequest Album { get; set; }

    /// <summary>Artistes invités identifiés par leur nom uniquement.</summary>
    public List<ArtistNameRequest> FeaturingArtists { get; set; } = new();

    [Required]
    [MinLength(1)]
    public required List<FingerprintCreateItem> Fingerprints { get; set; }
}
