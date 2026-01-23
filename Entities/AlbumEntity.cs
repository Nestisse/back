using System;

namespace Entities;

public class AlbumEntity
{
    public int Id { get; set; }
    public string Title { get; set; }
    public int ArtistId { get; set; }
    public string CoverImageUrl { get; set; } 

    public int ReleaseYear { get; set; }
}
