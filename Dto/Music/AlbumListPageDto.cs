namespace Dto.Music;

public class AlbumListPageDto
{
    public required List<AlbumListItemDto> Items { get; init; }

    public int TotalCount { get; init; }

    public int MusicTotalCount { get; init; }

    public int Page { get; init; }

    public int PageSize { get; init; }

    public int TotalPages { get; init; }
}
