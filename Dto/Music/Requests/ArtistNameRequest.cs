using System.ComponentModel.DataAnnotations;

namespace Dto.Music.Requests;

public class ArtistNameRequest
{
    [Required]
    [MinLength(1)]
    public required string Name { get; set; }
}
