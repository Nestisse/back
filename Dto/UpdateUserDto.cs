using System.ComponentModel.DataAnnotations;

namespace Dto;

public class UpdateUserDto
{
    public string? UserName { get; set; }

    [EmailAddress]
    public string? Email { get; set; }
}
