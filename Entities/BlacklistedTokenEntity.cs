namespace Entities;

/// <summary>
/// Tokens excluded from match queries (populated manually or via SQL; no app-side detection yet).
/// </summary>
public class BlacklistedTokenEntity
{
    public long Token { get; set; }

    public DateTime DetectedAt { get; set; }

    public int MusicCount { get; set; }
}
