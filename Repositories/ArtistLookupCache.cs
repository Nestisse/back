using Entities;
using Microsoft.EntityFrameworkCore;
using Shared;

namespace Repositories;

/// <summary>
/// Per-request artist cache: accent-insensitive lookup and canonical spelling upgrade.
/// Does not call SaveChanges; the caller's transaction owns persistence.
/// </summary>
public sealed class ArtistLookupCache
{
    private readonly Dictionary<string, ArtistEntity> _byKey = new(StringComparer.Ordinal);
    private bool _indexLoaded;

    public async Task<ArtistEntity> GetOrCreateAsync(AppDB db, string artistName)
    {
        var name = artistName.Trim();
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentException("Artist name is required.", nameof(artistName));
        }

        var key = ArtistCanonical.LookupKey(name);
        if (_byKey.TryGetValue(key, out var cached))
        {
            UpgradeDisplayName(cached, name);
            return cached;
        }

        await EnsureIndexAsync(db);
        if (_byKey.TryGetValue(key, out cached))
        {
            UpgradeDisplayName(cached, name);
            return cached;
        }

        var artist = new ArtistEntity { Name = name };
        await db.Artists.AddAsync(artist);
        _byKey[key] = artist;
        return artist;
    }

    private async Task EnsureIndexAsync(AppDB db, bool forceReload = false)
    {
        if (_indexLoaded && !forceReload)
        {
            return;
        }

        var artists = await db.Artists.ToListAsync();
        _byKey.Clear();
        foreach (var artist in artists)
        {
            var key = ArtistCanonical.LookupKey(artist.Name);
            if (_byKey.TryGetValue(key, out var existing))
            {
                var canonical = ArtistCanonical.PickCanonicalName(existing.Name, artist.Name);
                if (canonical != existing.Name)
                {
                    existing.Name = canonical;
                }

                continue;
            }

            _byKey[key] = artist;
        }

        _indexLoaded = true;
    }

    private static void UpgradeDisplayName(ArtistEntity artist, string candidateName)
    {
        var canonical = ArtistCanonical.PickCanonicalName(artist.Name, candidateName);
        if (canonical != artist.Name)
        {
            artist.Name = canonical;
        }
    }
}
