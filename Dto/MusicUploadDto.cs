using Microsoft.AspNetCore.Http;
using System.ComponentModel.DataAnnotations;

namespace Dto;

public class MusicUploadDto
{
    [Required]
    public MusicDto Music { get; set; }

    [Required]
    public List<FingerprintDto> Fingerprints { get; set; } = new List<FingerprintDto>();
}
