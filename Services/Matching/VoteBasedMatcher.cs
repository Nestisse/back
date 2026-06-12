using Dto.Query;
using Entities;

namespace Services.Matching;

public sealed class VoteBasedMatcher
{
    public Dictionary<int, int> ScoreByMusicId(
        IEnumerable<FingerprintEntity> dbFingerprints,
        IReadOnlyList<QueryFingerprintDto> query)
    {
        var scores = new Dictionary<int, int>();
        foreach (var group in dbFingerprints.GroupBy(fp => fp.MusicId))
        {
            var score = ScoreMatchVoteBased(group, query);
            if (score > 0)
                scores[group.Key] = score;
        }

        return scores;
    }

    private static int ScoreMatchVoteBased(
        IEnumerable<FingerprintEntity> reference,
        IReadOnlyList<QueryFingerprintDto> query)
    {
        var referenceList = reference as IList<FingerprintEntity> ?? reference.ToList();
        if (referenceList.Count == 0 || query.Count == 0)
            return 0;

        var index = new Dictionary<long, List<int>>(capacity: referenceList.Count);
        foreach (var fp in referenceList)
        {
            if (!index.TryGetValue(fp.Token, out var times))
            {
                times = [];
                index[fp.Token] = times;
            }
            times.Add(fp.AnchorTime);
        }

        var tooCommon = Math.Max(200, referenceList.Count / 150);
        foreach (var kv in index)
        {
            if (kv.Value.Count > tooCommon)
            {
                kv.Value.Clear();
            }
        }

        var offsetBinCount = new Dictionary<int, int>(capacity: query.Count);
        var bestBinVotes = 0;
        var bestBin = 0;
        const int offsetQuantization = 2;

        foreach (var fpq in query)
        {
            if (!index.TryGetValue(fpq.Token, out var times) || times.Count == 0)
                continue;

            for (var i = 0; i < times.Count; i++)
            {
                var off = times[i] - fpq.AnchorTime;
                var bin = off / offsetQuantization;

                offsetBinCount.TryGetValue(bin, out var c);
                c++;
                offsetBinCount[bin] = c;

                if (c > bestBinVotes)
                {
                    bestBinVotes = c;
                    bestBin = bin;
                }
            }
        }

        if (bestBinVotes == 0)
            return 0;

        var offsetCount = new Dictionary<int, int>(capacity: query.Count);
        var bestExact = 0;
        foreach (var fpq in query)
        {
            if (!index.TryGetValue(fpq.Token, out var times) || times.Count == 0)
                continue;

            for (var i = 0; i < times.Count; i++)
            {
                var off = times[i] - fpq.AnchorTime;
                var bin = off / offsetQuantization;
                if (Math.Abs(bin - bestBin) > 1)
                    continue;

                offsetCount.TryGetValue(off, out var c);
                c++;
                offsetCount[off] = c;

                if (c > bestExact)
                    bestExact = c;
            }
        }

        return bestExact;
    }
}
