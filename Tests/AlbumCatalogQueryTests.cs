using FluentAssertions;
using Shared;

namespace Tests;

public class AlbumCatalogQueryTests
{
    [Theory]
    [InlineData(null, 24)]
    [InlineData(0, 24)]
    [InlineData(-1, 24)]
    [InlineData(101, 24)]
    [InlineData(10, 10)]
    [InlineData(100, 100)]
    public void FromRequest_NormalizesPageSize(int? pageSize, int expected)
    {
        var query = AlbumCatalogQuery.FromRequest(1, pageSize, null, null, null);

        query.PageSize.Should().Be(expected);
    }

    [Theory]
    [InlineData(null, 1)]
    [InlineData(0, 1)]
    [InlineData(-3, 1)]
    [InlineData(2, 2)]
    public void FromRequest_NormalizesPage(int? page, int expected)
    {
        var query = AlbumCatalogQuery.FromRequest(page, 10, null, null, null);

        query.Page.Should().Be(expected);
    }
}
