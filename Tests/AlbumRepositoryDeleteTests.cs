using Entities;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Repositories;

namespace Tests;

public class AlbumRepositoryDeleteTests : IDisposable
{
    private readonly Microsoft.Data.Sqlite.SqliteConnection _connection;
    private readonly AppDB _db;
    private readonly AlbumRepository _albumRepository;

    public AlbumRepositoryDeleteTests()
    {
        (_connection, _db) = SqliteCatalogTestDb.Create();
        _albumRepository = new AlbumRepository(_db);
    }

    [Fact]
    public async Task DeleteAsync_RemovesAlbum_Musics_Fingerprints_AndOrphanArtist()
    {
        var artist = new ArtistEntity { Name = "Solo Artist" };
        _db.Artists.Add(artist);
        await _db.SaveChangesAsync();

        var album = new AlbumEntity
        {
            Title = "Only Album",
            ArtistId = artist.Id,
            CoverImageUrl = "",
            ReleaseYear = 2024,
        };
        _db.Albums.Add(album);
        await _db.SaveChangesAsync();

        var music = new MusicEntity
        {
            Title = "Track",
            Duration = 200,
            AlbumId = album.Id,
        };
        _db.Musics.Add(music);
        await _db.SaveChangesAsync();

        _db.Fingerprints.Add(new FingerprintEntity
        {
            MusicId = music.Id,
            Token = 1,
            AnchorTime = 0,
        });
        await _db.SaveChangesAsync();

        (await _albumRepository.DeleteAsync(album.Id)).Should().BeTrue();

        (await _db.Albums.FindAsync(album.Id)).Should().BeNull();
        (await _db.Musics.FindAsync(music.Id)).Should().BeNull();
        (await _db.Fingerprints.CountAsync()).Should().Be(0);
        (await ArtistExistsAsync(artist.Id)).Should().BeFalse();
    }

    [Fact]
    public async Task DeleteAsync_RemovesFeaturingOnlyArtist_WhenLastAlbumDeleted()
    {
        var mainArtist = new ArtistEntity { Name = "Main" };
        var guest = new ArtistEntity { Name = "Guest Star" };
        _db.Artists.AddRange(mainArtist, guest);
        await _db.SaveChangesAsync();

        var album = new AlbumEntity
        {
            Title = "Only",
            ArtistId = mainArtist.Id,
            CoverImageUrl = "",
            ReleaseYear = 2024,
        };
        _db.Albums.Add(album);
        await _db.SaveChangesAsync();

        _db.Musics.Add(new MusicEntity
        {
            Title = "Feat",
            Duration = 100,
            AlbumId = album.Id,
            FeaturingArtists = [guest],
        });
        await _db.SaveChangesAsync();

        (await _albumRepository.DeleteAsync(album.Id)).Should().BeTrue();

        (await ArtistExistsAsync(guest.Id)).Should().BeFalse();
        (await ArtistExistsAsync(mainArtist.Id)).Should().BeFalse();
    }

    [Fact]
    public async Task DeleteAsync_KeepsArtist_WhenStillFeaturedOnAnotherTrack()
    {
        var mainArtist = new ArtistEntity { Name = "Main" };
        var guest = new ArtistEntity { Name = "Guest Star" };
        _db.Artists.AddRange(mainArtist, guest);
        await _db.SaveChangesAsync();

        var albumA = new AlbumEntity
        {
            Title = "A",
            ArtistId = mainArtist.Id,
            CoverImageUrl = "",
            ReleaseYear = 2020,
        };
        var albumB = new AlbumEntity
        {
            Title = "B",
            ArtistId = mainArtist.Id,
            CoverImageUrl = "",
            ReleaseYear = 2021,
        };
        _db.Albums.AddRange(albumA, albumB);
        await _db.SaveChangesAsync();

        var trackOnB = new MusicEntity
        {
            Title = "Feat",
            Duration = 100,
            AlbumId = albumB.Id,
            FeaturingArtists = [guest],
        };
        _db.Musics.Add(trackOnB);
        await _db.SaveChangesAsync();

        (await _albumRepository.DeleteAsync(albumA.Id)).Should().BeTrue();

        (await _db.Albums.FindAsync(albumA.Id)).Should().BeNull();
        (await ArtistExistsAsync(guest.Id)).Should().BeTrue();
        (await ArtistExistsAsync(mainArtist.Id)).Should().BeTrue();
    }

    [Fact]
    public async Task DeleteAsync_WhenAlbumMissing_ReturnsFalse()
    {
        (await _albumRepository.DeleteAsync(999_999)).Should().BeFalse();
    }

    [Fact]
    public async Task DeleteManyAsync_DeletesMultipleAlbums_InOneTransaction()
    {
        var artist = new ArtistEntity { Name = "Batch Artist" };
        _db.Artists.Add(artist);
        await _db.SaveChangesAsync();

        var albumA = new AlbumEntity
        {
            Title = "A",
            ArtistId = artist.Id,
            CoverImageUrl = "",
            ReleaseYear = 2020,
        };
        var albumB = new AlbumEntity
        {
            Title = "B",
            ArtistId = artist.Id,
            CoverImageUrl = "",
            ReleaseYear = 2021,
        };
        _db.Albums.AddRange(albumA, albumB);
        await _db.SaveChangesAsync();

        var result = await _albumRepository.DeleteManyAsync([albumA.Id, albumB.Id, 999_999]);

        result.DeletedIds.Should().BeEquivalentTo([albumA.Id, albumB.Id]);
        result.NotFoundIds.Should().BeEquivalentTo([999_999]);
        (await _db.Albums.CountAsync()).Should().Be(0);
        (await ArtistExistsAsync(artist.Id)).Should().BeFalse();
    }

    [Fact]
    public async Task UpdateCatalogAsync_CreatesArtistAndPrunesPreviousOrphan()
    {
        var artist = new ArtistEntity { Name = "Nova" };
        _db.Artists.Add(artist);
        await _db.SaveChangesAsync();

        var album = new AlbumEntity
        {
            Title = "Old",
            ArtistId = artist.Id,
            CoverImageUrl = "",
            ReleaseYear = 2020,
        };
        _db.Albums.Add(album);
        await _db.SaveChangesAsync();

        var updated = await _albumRepository.UpdateCatalogAsync(
            album.Id,
            "Renamed",
            "Lyra",
            "https://example.com/cover.jpg",
            2025);

        updated.Should().NotBeNull();
        updated!.Title.Should().Be("Renamed");
        updated.ReleaseYear.Should().Be(2025);
        (await _db.Artists.AnyAsync(a => a.Name == "Lyra")).Should().BeTrue();
        (await _db.Artists.AnyAsync(a => a.Name == "Nova")).Should().BeFalse();
    }

    private Task<bool> ArtistExistsAsync(int id) =>
        _db.Artists.AsNoTracking().AnyAsync(a => a.Id == id);

    public void Dispose()
    {
        _db.Dispose();
        _connection.Dispose();
    }
}
