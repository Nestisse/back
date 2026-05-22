using System.Globalization;
using System.Runtime.CompilerServices;
using System.Threading.Channels;

namespace StubEntities;

public readonly record struct FingerprintCsvRow(int MusicId, long Token, int AnchorTime);

/// <summary>
/// Lecture rapide des CSV fingerprints (MusicId,Token,AnchorTime) sans allocations par champ.
/// </summary>
public static class FingerprintCsvParser
{
    private const int ReadBufferSize = 1024 * 1024;

    public static IEnumerable<FingerprintCsvRow> StreamRows(string? csvDirectory = null)
    {
        csvDirectory ??= StubCsvPathResolver.ResolveCsvDirectory("Fingerprints");
        var csvFiles = Directory
            .GetFiles(csvDirectory, "*.csv", SearchOption.TopDirectoryOnly)
            .OrderBy(path => path, StringComparer.OrdinalIgnoreCase);

        foreach (var csvPath in csvFiles)
        {
            foreach (var row in StreamRowsFromFile(csvPath))
            {
                yield return row;
            }
        }
    }

    public static async Task StreamRowsParallelAsync(
        Action<FingerprintCsvRow> writeRow,
        CancellationToken cancellationToken = default,
        string? csvDirectory = null,
        int? maxDegreeOfParallelism = null)
    {
        csvDirectory ??= StubCsvPathResolver.ResolveCsvDirectory("Fingerprints");
        var csvFiles = Directory
            .GetFiles(csvDirectory, "*.csv", SearchOption.TopDirectoryOnly)
            .OrderBy(path => path, StringComparer.OrdinalIgnoreCase)
            .ToArray();

        if (csvFiles.Length == 0)
        {
            return;
        }

        _ = maxDegreeOfParallelism ?? Math.Clamp(Environment.ProcessorCount, 2, 8);

        var channel = Channel.CreateBounded<FingerprintCsvRow>(
            new BoundedChannelOptions(80_000)
            {
                FullMode = BoundedChannelFullMode.Wait,
                SingleReader = true,
                SingleWriter = false,
            });

        var pendingProducers = csvFiles.Length;
        var producers = csvFiles.Select(path => Task.Run(async () =>
        {
            try
            {
                foreach (var row in StreamRowsFromFile(path))
                {
                    await channel.Writer.WriteAsync(row, cancellationToken);
                }
            }
            finally
            {
                if (Interlocked.Decrement(ref pendingProducers) == 0)
                {
                    channel.Writer.TryComplete();
                }
            }
        }, cancellationToken)).ToArray();

        var consumer = Task.Run(async () =>
        {
            await foreach (var row in channel.Reader.ReadAllAsync(cancellationToken))
            {
                writeRow(row);
            }
        }, cancellationToken);

        await Task.WhenAll(producers.Append(consumer));
    }

    private static IEnumerable<FingerprintCsvRow> StreamRowsFromFile(string csvPath)
    {
        using var reader = new StreamReader(
            csvPath,
            encoding: System.Text.Encoding.UTF8,
            detectEncodingFromByteOrderMarks: true,
            bufferSize: ReadBufferSize);

        string? line;
        while ((line = reader.ReadLine()) != null)
        {
            if (TryParseLine(line.AsSpan(), out var row))
            {
                yield return row;
            }
        }
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static bool TryParseLine(ReadOnlySpan<char> line, out FingerprintCsvRow row)
    {
        row = default;
        if (line.IsEmpty)
        {
            return false;
        }

        if (line.StartsWith("MusicId", StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        var comma1 = line.IndexOf(',');
        if (comma1 <= 0)
        {
            return false;
        }

        var rest = line[(comma1 + 1)..];
        var comma2 = rest.IndexOf(',');
        if (comma2 <= 0)
        {
            return false;
        }

        if (!int.TryParse(line[..comma1], NumberStyles.Integer, CultureInfo.InvariantCulture, out var musicId))
        {
            return false;
        }

        if (!long.TryParse(rest[..comma2], NumberStyles.Integer, CultureInfo.InvariantCulture, out var token))
        {
            return false;
        }

        if (!int.TryParse(rest[(comma2 + 1)..], NumberStyles.Integer, CultureInfo.InvariantCulture, out var anchorTime))
        {
            return false;
        }

        row = new FingerprintCsvRow(musicId, token, anchorTime);
        return true;
    }
}
