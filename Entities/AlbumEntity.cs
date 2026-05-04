using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Entities;

public class AlbumEntity
{
    [Key]
    public int Id { get; set; }
    public string? Title { get; set; }
    public int Year { get; set; }
    public string? CoverPath { get; set; }
    public AlbumType Type { get; set; }
    public int ArtistId { get; set; }

    [ForeignKey(nameof(ArtistId))]
    public ArtistEntity Artist { get; set; }
}

public enum AlbumType
{
    Single,
    Album
}