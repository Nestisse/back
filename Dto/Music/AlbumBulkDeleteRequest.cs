using System.ComponentModel.DataAnnotations;

namespace Dto.Music;

public class AlbumBulkDeleteRequest
{
    [Required]
    [MinLength(1)]
    public required List<int> Ids { get; set; }
}

public class AlbumBulkDeleteResponse
{
    public int DeletedCount { get; set; }

    public List<int> NotFoundIds { get; set; } = [];
}
