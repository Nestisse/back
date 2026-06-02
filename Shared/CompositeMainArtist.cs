namespace Shared;

public static class CompositeMainArtist
{
    /// <summary>
    /// Comma-separated main artist: first segment is album main, remainder are featuring.
    /// </summary>
    public static (string MainArtist, IReadOnlyList<string> ExtraFeaturing) Parse(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw))
        {
            return (string.Empty, []);
        }

        var parts = new List<string>();
        foreach (var segment in raw.Split(',', StringSplitOptions.TrimEntries))
        {
            if (!string.IsNullOrWhiteSpace(segment))
            {
                parts.Add(segment);
            }
        }

        if (parts.Count == 0)
        {
            return (string.Empty, []);
        }

        return (parts[0], parts.Skip(1).ToList());
    }
}
