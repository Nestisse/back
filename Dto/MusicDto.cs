namespace Dto;

public class MusicDto
{
    public int Id { get; set; }
    public string Title { get; set; }
    public float Duration { get; set; }

    public AlbumDto Album { get; set; }
}
