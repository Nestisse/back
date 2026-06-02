using FluentAssertions;
using Shared;

namespace Tests;

public class ArtistCreditsParserTests
{
    [Fact]
    public void Parse_SplitsCommaSeparatedArtists()
    {
        var result = ArtistCreditsParser.Parse("Vald, Vladimir Cauchemar, TODIEFOR");

        result.MainArtist.Should().Be("Vald");
        result.FeaturingArtists.Should().BeEquivalentTo(["Vladimir Cauchemar", "TODIEFOR"]);
    }

    [Fact]
    public void Parse_SplitsFeatKeyword()
    {
        var result = ArtistCreditsParser.Parse("Vald feat. TODIEFOR");

        result.MainArtist.Should().Be("Vald");
        result.FeaturingArtists.Should().BeEquivalentTo(["TODIEFOR"]);
    }

    [Fact]
    public void Normalize_MergesMainAndExplicitFeaturing()
    {
        var (main, feats) = ArtistCreditsParser.Normalize(
            "Vald, Vladimir Cauchemar",
            ["TODIEFOR", "Echelon"]);

        main.Should().Be("Vald");
        feats.Should().BeEquivalentTo(["Vladimir Cauchemar", "TODIEFOR", "Echelon"]);
    }

    [Fact]
    public void Normalize_SplitsCommaSeparatedFeaturingEntry()
    {
        var (main, feats) = ArtistCreditsParser.Normalize(
            "Vald",
            ["Vladimir Cauchemar, TODIEFOR"]);

        main.Should().Be("Vald");
        feats.Should().BeEquivalentTo(["Vladimir Cauchemar", "TODIEFOR"]);
    }

    [Fact]
    public void Normalize_DedupesMainFromFeaturing()
    {
        var (main, feats) = ArtistCreditsParser.Normalize("Vald, Echelon", ["Vald", "Echelon"]);

        main.Should().Be("Vald");
        feats.Should().BeEquivalentTo(["Echelon"]);
    }
}
