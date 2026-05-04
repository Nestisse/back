using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using Entities;

namespace Dto;

public class AlbumUploadDto
{
    [Required]
    public ArtistDto MainArtist { get; set; }

    public string? Title { get; set; }

    public int? Year { get; set; }

    [JsonConverter(typeof(JsonStringEnumConverter))]
    public AlbumType? Type { get; set; }

    public string? CoverPath { get; set; }
}