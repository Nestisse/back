using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Entities;

public class MusicEntity
{
    [Key]
    public int Id { get; set; }
    public string Title { get; set; }
    public float Duration { get; set; }

    [ForeignKey(nameof(Album))]
    public int AlbumId { get; set; }
    public AlbumEntity Album { get; set; }
}