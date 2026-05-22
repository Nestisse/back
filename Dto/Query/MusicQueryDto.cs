namespace Dto.Query;

public class MusicQueryDto : PaginatedQueryDto
{
    public string? Title { get; set; }
    public int? AlbumId { get; set; }
}
