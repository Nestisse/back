using System;
using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using Entities;

namespace Dto;

public class AlbumDto
{
    public int Id { get; set; }

    [Required]
    public ArtistDto MainArtist { get; set; }
    [Required]
    public string Title { get; set; }
    public int Year { get; set; }

    [Required]
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public AlbumType Type { get; set; }
    public string? CoverPath { get; set; }
}
