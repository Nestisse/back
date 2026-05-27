namespace Dto.Music;

public class AlbumListItemDto
{
    public int Id { get; set; }
    public required string Title { get; set; }
    public required ArtistDto Artist { get; set; }
    public string? CoverImageUrl { get; set; }
    public int ReleaseYear { get; set; }
    public int MusicCount { get; set; }
}
