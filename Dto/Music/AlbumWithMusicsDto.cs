namespace Dto.Music;

public class AlbumWithMusicsDto
{
    public int Id { get; set; }
    public required string Title { get; set; }
    public required ArtistDto Artist { get; set; }
    public string? CoverImageUrl { get; set; }
    public int ReleaseYear { get; set; }

    public List<MusicSummaryDto> Musics { get; set; } = new();
}
