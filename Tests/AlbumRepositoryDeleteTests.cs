using Entities;
using FluentAssertions;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Repositories;

namespace Tests;

public class AlbumRepositoryDeleteTests : IDisposable
{
    private readonly SqliteConnection _connection;
    private readonly AppDB _db;
    private readonly AlbumRepository _albumRepository;
    private readonly MusicRepository _musicRepository;

    public AlbumRepositoryDeleteTests()
    {
        _connection = new SqliteConnection("Data Source=:memory:;Foreign Keys=True");
        _connection.Open();

        var options = new DbContextOptionsBuilder<AppDB>()
            .UseSqlite(_connection)
            .Options;

        _db = new CascadeTestAppDb(options);
        _db.Database.EnsureCreated();
        _albumRepository = new AlbumRepository(_db);
        _musicRepository = new MusicRepository(_db);
    }

    private sealed class CascadeTestAppDb(DbContextOptions<AppDB> options) : AppDB(options)
    {
        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);

            builder.Entity<MusicEntity>()
                .HasOne(m => m.Album)
                .WithMany(a => a.Musics)
                .HasForeignKey(m => m.AlbumId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.Entity<FingerprintEntity>()
                .HasOne(f => f.Music)
                .WithMany()
                .HasForeignKey(f => f.MusicId)
                .OnDelete(DeleteBehavior.Cascade);
        }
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
        (await _db.Artists.FindAsync(artist.Id)).Should().BeNull();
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
        (await _db.Artists.FindAsync(guest.Id)).Should().NotBeNull();
        (await _db.Artists.FindAsync(mainArtist.Id)).Should().NotBeNull();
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
        (await _db.Artists.FindAsync(artist.Id)).Should().BeNull();
    }

    [Fact]
    public async Task UpdateCatalogAsync_CreatesArtistAndUpdatesAlbum_Atomically()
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
    }

    public void Dispose()
    {
        _db.Dispose();
        _connection.Dispose();
    }
}
