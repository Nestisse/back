using System.ComponentModel.DataAnnotations;

namespace Dto.Music.Requests;

public class AlbumUpdateRequest
{
    [Required]
    [MinLength(1)]
    public required string Title { get; set; }

    [Required]
    public required ArtistNameRequest MainArtist { get; set; }

    public string? CoverImageUrl { get; set; }

    [Range(1800, 3000)]
    public int? ReleaseYear { get; set; }
}
