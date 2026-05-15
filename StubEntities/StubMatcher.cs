using Dto.Query;
using Shared;

namespace StubEntities;

public sealed class StubMatcher : IMatcher<MatchQueryDto>
{
    public Task<int?> FindBestMatch(MatchQueryDto query)
    {
        var musics = StubCatalog.Instance.Musics;
        if (musics.Count == 0)
        {
            return Task.FromResult<int?>(null);
        }

        var idx = Random.Shared.Next(musics.Count);
        return Task.FromResult<int?>(musics[idx].Id);
    }
}

