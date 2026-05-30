namespace Shared;

public sealed class AlbumCatalogQuery
{
    public const int DefaultPage = 1;
    public const int DefaultPageSize = 24;
    public const int MaxPageSize = 100;

    public int Page { get; init; } = DefaultPage;

    public int PageSize { get; init; } = DefaultPageSize;

    public string Search { get; init; } = string.Empty;

    public string SortBy { get; init; } = "title";

    public string SortDir { get; init; } = "asc";

    public static AlbumCatalogQuery FromRequest(
        int? page,
        int? pageSize,
        string? search,
        string? sortBy,
        string? sortDir)
    {
        var normalizedPage = page is > 0 ? page.Value : DefaultPage;
        var normalizedPageSize = pageSize is > 0 and <= MaxPageSize
            ? pageSize.Value
            : DefaultPageSize;

        var normalizedSortBy = sortBy?.Trim().ToLowerInvariant() switch
        {
            "artist" => "artist",
            "tracks" => "tracks",
            "year" => "year",
            _ => "title",
        };

        var normalizedSortDir = sortDir?.Trim().ToLowerInvariant() == "desc" ? "desc" : "asc";

        return new AlbumCatalogQuery
        {
            Page = normalizedPage,
            PageSize = normalizedPageSize,
            Search = search?.Trim() ?? string.Empty,
            SortBy = normalizedSortBy,
            SortDir = normalizedSortDir,
        };
    }
}
