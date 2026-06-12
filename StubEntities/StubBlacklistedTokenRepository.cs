using Shared;

namespace StubEntities;

public sealed class StubBlacklistedTokenRepository : IBlacklistedTokenRepository
{
    private readonly HashSet<long> _blacklisted = [];

    public IReadOnlySet<long> BlacklistedTokens => _blacklisted;

    public void BlacklistToken(long token) => _blacklisted.Add(token);

    public Task<int> DetectNewBlacklistedTokensAsync(
        int minDistinctMusicCount,
        CancellationToken cancellationToken = default) =>
        Task.FromResult(0);
}
