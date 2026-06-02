namespace Shared;

public static class FeaturingArtistNames
{
    public static List<string> Normalize(
        string? mainArtistName,
        IEnumerable<string>? explicitFeaturing)
    {
        var main = mainArtistName?.Trim() ?? string.Empty;
        var mainKey = ArtistCanonical.LookupKey(main);
        var canonicalByKey = new Dictionary<string, string>(StringComparer.Ordinal);

        if (explicitFeaturing == null)
        {
            return [];
        }

        foreach (var raw in explicitFeaturing)
        {
            if (string.IsNullOrWhiteSpace(raw))
            {
                continue;
            }

            foreach (var name in raw.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
            {
                var key = ArtistCanonical.LookupKey(name);
                if (!string.IsNullOrEmpty(mainKey) && key == mainKey)
                {
                    continue;
                }

                if (canonicalByKey.TryGetValue(key, out var existing))
                {
                    canonicalByKey[key] = ArtistCanonical.PickCanonicalName(existing, name);
                }
                else
                {
                    canonicalByKey[key] = name;
                }
            }
        }

        return [.. canonicalByKey.Values];
    }
}
