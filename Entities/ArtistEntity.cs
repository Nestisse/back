using System.ComponentModel.DataAnnotations;

namespace Entities;

public class ArtistEntity
{
    [Key]
    public int Id { get; set; }
    public string Name { get; set; }
}
