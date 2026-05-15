namespace StubEntities;

internal static class StubCsvLoader
{
    public static List<T> Load<T>(
        string csvPath,
        string headerPrefix,
        int minColumns,
        Func<string[], T> mapRow
    )
    {
        if (!File.Exists(csvPath))
        {
            throw new FileNotFoundException($"Unable to find the CSV file: {csvPath}", csvPath);
        }

        var lines = File.ReadAllLines(csvPath)
            .Where(line => !string.IsNullOrWhiteSpace(line))
            .ToList();

        if (lines.Count == 0)
        {
            return new List<T>();
        }

        var startIndex = lines[0].StartsWith(headerPrefix, StringComparison.OrdinalIgnoreCase) ? 1 : 0;
        var items = new List<T>();

        for (var index = startIndex; index < lines.Count; index++)
        {
            var parts = SplitCsvLine(lines[index]);
            if (parts.Length < minColumns)
            {
                continue;
            }

            try
            {
                var item = mapRow(parts);
                items.Add(item);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error parsing line {index + 1} in {csvPath}: {ex.Message}");
            }
        }

        return items;
    }

    private static string[] SplitCsvLine(string line)
    {
        var fields = new List<string>();
        var current = new System.Text.StringBuilder();
        var inQuotes = false;

        for (var i = 0; i < line.Length; i++)
        {
            var c = line[i];

            if (c == '"')
            {
                if (inQuotes && i + 1 < line.Length && line[i + 1] == '"')
                {
                    current.Append('"');
                    i++;
                }
                else
                {
                    inQuotes = !inQuotes;
                }

                continue;
            }

            if (c == ',' && !inQuotes)
            {
                fields.Add(current.ToString().Trim());
                current.Clear();
                continue;
            }

            current.Append(c);
        }

        fields.Add(current.ToString().Trim());
        return fields.ToArray();
    }
}