using FluentAssertions;
using Shared;

namespace Tests;

public class CompositeMainArtistTests
{
    [Fact]
    public void Parse_SplitsCommaSeparatedMainArtist()
    {
        var (main, extra) = CompositeMainArtist.Parse("Vald, Vladimir Cauchemar, TODIEFOR");

        main.Should().Be("Vald");
        extra.Should().BeEquivalentTo(["Vladimir Cauchemar", "TODIEFOR"]);
    }

    [Fact]
    public void Parse_SingleName_ReturnsEmptyFeaturing()
    {
        var (main, extra) = CompositeMainArtist.Parse("Laylow");

        main.Should().Be("Laylow");
        extra.Should().BeEmpty();
    }
}
