using System.Globalization;
using System.Text;

namespace Shared;

public static class ArtistCanonical
{
    public static string LookupKey(string name)
    {
        var normalized = name.Trim().Normalize(NormalizationForm.FormD);
        var builder = new StringBuilder(normalized.Length);
        foreach (var ch in normalized)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(ch) != UnicodeCategory.NonSpacingMark)
            {
                builder.Append(ch);
            }
        }

        return builder.ToString().Normalize(NormalizationForm.FormKC).ToLowerInvariant();
    }

    public static string PickCanonicalName(string existing, string candidate)
    {
        var existingScore = AccentLetterCount(existing);
        var candidateScore = AccentLetterCount(candidate);
        if (candidateScore > existingScore)
        {
            return candidate.Trim();
        }

        if (candidateScore < existingScore)
        {
            return existing.Trim();
        }

        return candidate.Trim().Length > existing.Trim().Length
            ? candidate.Trim()
            : existing.Trim();
    }

    private static int AccentLetterCount(string name)
    {
        var count = 0;
        foreach (var ch in name.Normalize(NormalizationForm.FormD))
        {
            if (CharUnicodeInfo.GetUnicodeCategory(ch) == UnicodeCategory.NonSpacingMark)
            {
                count++;
            }
        }

        return count;
    }
}
