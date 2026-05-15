namespace Dto.Music;

public class AlbumDto
{
    public int Id { get; set; }
    public required string Title { get; set; }
    public required ArtistDto Artist { get; set; }
    public string? CoverImageUrl { get; set; } = null;
    public int? ReleaseYear { get; set; } = null;
}
