namespace Dto.Music;

public class MusicSummaryDto
{
    public int Id { get; set; }

    public required string Title { get; set; }

    public int Duration { get; set; }

    public List<ArtistDto> FeaturingArtists { get; set; } = new();
}
