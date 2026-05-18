namespace Dto.Query;

public abstract class PaginatedQueryDto
{
    public string? SortBy { get; set; }
    public bool Descending { get; set; } = false;
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 10;
}
