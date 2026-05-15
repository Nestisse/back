namespace Dto;

public class AlbumWithMusicsDto : AlbumDto
{
    public List<MusicSummaryDto> Musics { get; set; } = new();
}

