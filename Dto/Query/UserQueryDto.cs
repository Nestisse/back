namespace Dto.Query;

public class UserQueryDto : PaginatedQueryDto
{
    public string? Username { get; set; }
    public string? Email { get; set; }
    public string? Role { get; set; }
}
