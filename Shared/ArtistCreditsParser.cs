using System.Text.RegularExpressions;

namespace Shared;

public sealed record ParsedArtistCredits(string MainArtist, IReadOnlyList<string> FeaturingArtists);

/// <summary>
/// Splits "Main, Feat1" or "Main feat. Feat1" into a main artist and featuring list.
/// </summary>
public static partial class ArtistCreditsParser
{
    private static readonly Regex FeatPattern = FeatRegex();

    public static ParsedArtistCredits Parse(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw))
        {
            return new ParsedArtistCredits(string.Empty, []);
        }

        var tokens = SplitTokens(raw.Trim());
        if (tokens.Count == 0)
        {
            return new ParsedArtistCredits(string.Empty, []);
        }

        var main = tokens[0];
        var mainKey = main.ToLowerInvariant();
        var featuring = new List<string>();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (var token in tokens.Skip(1))
        {
            if (string.Equals(token, main, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            if (seen.Add(token))
            {
                featuring.Add(token);
            }
        }

        return new ParsedArtistCredits(main, featuring);
    }

    public static (string MainArtistName, IReadOnlyList<string> FeaturingArtistNames) Normalize(
        string? mainArtistRaw,
        IEnumerable<string>? explicitFeaturing)
    {
        var fromMain = Parse(mainArtistRaw);
        var merged = new List<string>(fromMain.FeaturingArtists);
        var seen = new HashSet<string>(merged, StringComparer.OrdinalIgnoreCase);

        if (explicitFeaturing != null)
        {
            foreach (var name in explicitFeaturing)
            {
                if (string.IsNullOrWhiteSpace(name))
                {
                    continue;
                }

                var parsed = Parse(name.Trim());
                var candidates = parsed.FeaturingArtists.Count > 0
                    ? parsed.FeaturingArtists
                    : string.IsNullOrWhiteSpace(parsed.MainArtist)
                        ? Array.Empty<string>()
                        : [parsed.MainArtist];

                foreach (var candidate in candidates)
                {
                    if (string.Equals(candidate, fromMain.MainArtist, StringComparison.OrdinalIgnoreCase))
                    {
                        continue;
                    }

                    if (seen.Add(candidate))
                    {
                        merged.Add(candidate);
                    }
                }
            }
        }

        return (fromMain.MainArtist, merged);
    }

    private static List<string> SplitTokens(string raw)
    {
        var normalized = FeatPattern.Replace(raw, ",");
        return normalized
            .Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)
            .Where(part => !string.IsNullOrWhiteSpace(part))
            .ToList();
    }

    [GeneratedRegex(@"\s*(?:\bfeat\.?|\bft\.?|\bfeaturing)\s*", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex FeatRegex();
}
