using System;

namespace Dto;

public class AlbumDto
{
    public int Id { get; set; }
    public string Title { get; set; }
    public ArtistDto Artist{ get; set; }
    public string CoverImageUrl { get; set; } 
    public int ReleaseYear { get; set; }
}   
