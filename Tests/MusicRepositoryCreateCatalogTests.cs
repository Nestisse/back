using Entities;
using FluentAssertions;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Repositories;
using Shared;

namespace Tests;

public class MusicRepositoryCreateCatalogTests : IDisposable
{
    private readonly SqliteConnection _connection;
    private readonly AppDB _db;
    private readonly MusicRepository _repository;

    public MusicRepositoryCreateCatalogTests()
    {
        _connection = new SqliteConnection("Data Source=:memory:;Foreign Keys=True");
        _connection.Open();

        var options = new DbContextOptionsBuilder<AppDB>()
            .UseSqlite(_connection)
            .Options;

        _db = new CatalogTestAppDb(options);
        _db.Database.EnsureCreated();
        _repository = new MusicRepository(_db);
    }

    private sealed class CatalogTestAppDb(DbContextOptions<AppDB> options) : AppDB(options)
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

            builder.Entity<ArtistEntity>()
                .HasIndex(a => a.Name)
                .IsUnique();

            builder.Entity<AlbumEntity>()
                .HasIndex(a => new { a.ArtistId, a.Title })
                .IsUnique();

            builder.Entity<MusicEntity>()
                .HasIndex(m => new { m.AlbumId, m.Title })
                .IsUnique();
        }
    }

    [Fact]
    public async Task CreateCatalogAsync_CreatesAlbumArtistMusicAndFingerprints_Atomically()
    {
        var created = await _repository.CreateCatalogAsync(new MusicCatalogCreate
        {
            Title = "Track One",
            Duration = 180,
            AlbumTitle = "Debut",
            MainArtistName = "Lyra",
            Fingerprints =
            [
                new FingerprintCreateData { Token = 10, AnchorTime = 0 },
                new FingerprintCreateData { Token = 20, AnchorTime = 5 },
            ],
        });

        created.Should().NotBeNull();
        created!.Title.Should().Be("Track One");
        (await _db.Artists.AnyAsync(a => a.Name == "Lyra")).Should().BeTrue();
        (await _db.Albums.AnyAsync(a => a.Title == "Debut")).Should().BeTrue();
        (await _db.Fingerprints.CountAsync(f => f.MusicId == created.Id)).Should().Be(2);
    }

    [Fact]
    public async Task CreateCatalogAsync_WhenTrackExists_ThrowsAndRollsBack()
    {
        var artist = new ArtistEntity { Name = "A" };
        _db.Artists.Add(artist);
        await _db.SaveChangesAsync();

        var album = new AlbumEntity
        {
            Title = "LP",
            ArtistId = artist.Id,
            CoverImageUrl = "",
            ReleaseYear = 2020,
        };
        _db.Albums.Add(album);
        await _db.SaveChangesAsync();

        _db.Musics.Add(new MusicEntity
        {
            Title = "Same",
            Duration = 60,
            AlbumId = album.Id,
        });
        await _db.SaveChangesAsync();

        var act = () => _repository.CreateCatalogAsync(new MusicCatalogCreate
        {
            Title = "Same",
            Duration = 120,
            AlbumTitle = "LP",
            MainArtistName = "A",
            Fingerprints = [new FingerprintCreateData { Token = 1, AnchorTime = 0 }],
        });

        await act.Should().ThrowAsync<InvalidOperationException>();
        (await _db.Fingerprints.CountAsync()).Should().Be(0);
    }

    [Fact]
    public async Task CreateCatalogAsync_ReusesSameAlbumAndArtist_WhenCalledTwice()
    {
        var first = await _repository.CreateCatalogAsync(new MusicCatalogCreate
        {
            Title = "Track One",
            Duration = 180,
            AlbumTitle = "Raw",
            MainArtistName = "Laylow",
            Fingerprints = [new FingerprintCreateData { Token = 10, AnchorTime = 0 }],
        });

        var second = await _repository.CreateCatalogAsync(new MusicCatalogCreate
        {
            Title = "Track Two",
            Duration = 200,
            AlbumTitle = "Raw",
            MainArtistName = "Laylow",
            Fingerprints = [new FingerprintCreateData { Token = 20, AnchorTime = 0 }],
        });

        first.Should().NotBeNull();
        second.Should().NotBeNull();
        second!.AlbumId.Should().Be(first!.AlbumId);
        (await _db.Artists.CountAsync(a => a.Name == "Laylow")).Should().Be(1);
        (await _db.Albums.CountAsync(a => a.Title == "Raw")).Should().Be(1);
        (await _db.Musics.CountAsync(m => m.AlbumId == first.AlbumId)).Should().Be(2);
    }

    public void Dispose()
    {
        _db.Dispose();
        _connection.Dispose();
    }
}
