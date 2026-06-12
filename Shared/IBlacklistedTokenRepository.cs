namespace Shared;

public interface IBlacklistedTokenRepository
{
    /// <summary>
    /// Detects tokens shared across too many musics and inserts them into <c>BlacklistedTokens</c>.
    /// Triggers purge matching rows from <c>FingerprintMatchIndex</c>.
    /// </summary>
    Task<int> DetectNewBlacklistedTokensAsync(
        int minDistinctMusicCount,
        CancellationToken cancellationToken = default);
}
