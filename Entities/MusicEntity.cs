namespace Entities;

public class MusicEntity
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public float Duration { get; set; }
    public int AlbumId { get; set; }

    public AlbumEntity? Album { get; set; }

}
