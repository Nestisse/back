using Shared;
using Dto.Query;
using Entities;
using Microsoft.Extensions.Logging;
namespace Services;

public class MatchingService : IMatcher<MatchQueryDto>
{
    // the music with most matches must have at least 1.5x more matches than the second best, to be accepted.
    private readonly double MIN_CONFIDENCE_RATIO = 1.5; 
    private const int OFFSET_BIN_SIZE = 50;
    private const int OFFSET_TOLERANCE_BINS = 1;
    private readonly IFingerprintsRepository<FingerprintEntity> _fingerprintsRepository;
    private readonly ILogger<MatchingService> _logger;

    public MatchingService(IFingerprintsRepository<FingerprintEntity> fingerprintsRepository, ILogger<MatchingService> logger)
    {
        _fingerprintsRepository = fingerprintsRepository;
        _logger = logger;
    }
    public async Task<int?> FindBestMatch(MatchQueryDto query)
    {
        _logger.LogInformation("Start matching - query fingerprints: {FingerprintCount}", query.Fingerprints.Count);
        List<long> queryHashes = query.Fingerprints.Select(f => f.Token).ToList();

        List<FingerprintEntity> dbFingerprints = await _fingerprintsRepository.GetMatches(queryHashes);
        _logger.LogInformation("Candidate DB fingerprints: {FingerprintCount}", dbFingerprints.Count);

        List<RawMatch> rawMatches = (from dbFp in dbFingerprints
                                     join queryFp in query.Fingerprints
                                     on dbFp.Token equals queryFp.Token
                                     select new RawMatch
                                     {
                                         MusicId = dbFp.MusicId,
                                         DbAnchorTime = dbFp.AnchorTime,
                                         QueryAnchorTime = queryFp.AnchorTime
                                     }).ToList();
        _logger.LogInformation("Raw matches built: {MatchCount}", rawMatches.Count);


        if (rawMatches == null || rawMatches.Count == 0)
        {
            _logger.LogWarning("No raw matches found.");
            return null;
        }

        return FindBestMatchFromRawMatches(rawMatches);
    }

    private Dictionary<(int MusicId, int OffsetBin), int> BuildMatchHistogram(List<RawMatch> rawMatches)
    {
        var histogram = new Dictionary<(int MusicId, int OffsetBin), int>();

        foreach (RawMatch match in rawMatches)
        {
            var timeOffset = match.DbAnchorTime - match.QueryAnchorTime;
            var offsetBin = (int)Math.Round((double)timeOffset / OFFSET_BIN_SIZE);
            var key = (match.MusicId, offsetBin);

            if (histogram.ContainsKey(key))
            {
                histogram[key]++;
            }
            else
            {
                histogram[key] = 1;
            }
        }
        return histogram;
    }

    private static int ComputeBestCountWithTolerance(
        IEnumerable<KeyValuePair<(int MusicId, int OffsetBin), int>> musicBins,
        int toleranceBins)
    {
        var bins = musicBins.ToDictionary(kv => kv.Key.OffsetBin, kv => kv.Value);
        var bestCount = 0;

        foreach (var center in bins.Keys)
        {
            var support = 0;
            for (var delta = -toleranceBins; delta <= toleranceBins; delta++)
            {
                if (bins.TryGetValue(center + delta, out var count))
                {
                    support += count;
                }
            }

            if (support > bestCount)
            {
                bestCount = support;
            }
        }

        return bestCount;
    }
    
    private int? FindBestMatchFromRawMatches(List<RawMatch> rawMatches)
    {
       Dictionary<(int MusicId, int TimeOffset), int> histogram = BuildMatchHistogram(rawMatches);
       
        List<HistogramResult> bestPerMusic = histogram
            .GroupBy(kv => kv.Key.MusicId)
            .Select(g => new HistogramResult
            {
                MusicId = g.Key,
                BestCount = ComputeBestCountWithTolerance(g, OFFSET_TOLERANCE_BINS),
            })
            .OrderByDescending(x => x.BestCount)
            .ToList();

        HistogramResult winner = bestPerMusic[0];
        HistogramResult? runnerUp = bestPerMusic.Count > 1 ? bestPerMusic[1] : null;

        _logger.LogInformation("Winner: MusicId={MusicId}, BestCount={BestCount}", winner.MusicId, winner.BestCount);
        if (runnerUp != null)
            _logger.LogInformation("Runner-up: MusicId={MusicId}, BestCount={BestCount}", runnerUp.MusicId, runnerUp.BestCount);

        double ratio = runnerUp == null ? double.MaxValue : (double)winner.BestCount / runnerUp.BestCount;
        _logger.LogInformation("Confidence ratio: {ratio}", ratio.ToString("F2"));

        if (ratio < MIN_CONFIDENCE_RATIO)
        {
            _logger.LogWarning("Rejected: ratio {ratio} < {MIN_CONFIDENCE_RATIO}", ratio.ToString("F2"), MIN_CONFIDENCE_RATIO);
            return null;
        }

        return winner.MusicId;
    }


}
