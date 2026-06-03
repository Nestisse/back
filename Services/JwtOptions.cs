namespace Services;

/// <summary>
/// JWT signing configuration, bound from the <c>Jwt</c> section
/// (overridable via <c>Jwt__Secret</c> / <c>Jwt__ExpireMinutes</c> environment variables).
/// </summary>
public sealed class JwtOptions
{
    public const string SectionName = "Jwt";

    /// <summary>Symmetric signing key. Required at runtime.</summary>
    public string? Secret { get; set; }

    /// <summary>Token lifetime in minutes.</summary>
    public int ExpireMinutes { get; set; } = 60;
}
