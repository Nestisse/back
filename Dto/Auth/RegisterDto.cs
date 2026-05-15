using System.ComponentModel.DataAnnotations;

namespace Dto.Auth;

public class RegisterDto
{
    [Required]
    [MinLength(1)]
    public required string Username { get; set; }

    [Required]
    [EmailAddress]
    public required string Email { get; set; }

    [Required]
    [MinLength(8)]
    public required string Password { get; set; }
}
