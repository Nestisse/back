using System;
using System.ComponentModel.DataAnnotations;

namespace Dto;

public class FingerprintDto
{
    [Required]
    public UInt32 Token { get; set; }
    [Required]
    public int AnchorTime { get; set; }

    public int MusicId { get; set; }
}
