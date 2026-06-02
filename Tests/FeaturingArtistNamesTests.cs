using FluentAssertions;
using Shared;

namespace Tests;

public class FeaturingArtistNamesTests
{
    [Fact]
    public void Normalize_DedupesAccentVariants_PrefersDiacritics()
    {
        var result = FeaturingArtistNames.Normalize(
            "Laylow",
            ["Nekfeu", "Foushee", "Fousheé"]);

        result.Should().BeEquivalentTo(["Nekfeu", "Fousheé"]);
    }
}
