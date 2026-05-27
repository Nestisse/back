using Entities;
using FluentAssertions;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Repositories;

namespace Tests;

/// <summary>
/// Integration tests for <see cref="MusicRepository.DeleteAsync"/> against SQLite in memory
/// with FK ON DELETE CASCADE on Fingerprints (same as InitialMigrations on PostgreSQL).
/// </summary>
public class MusicRepositoryDeleteTests : IDisposable
{
    private readonly SqliteConnection _connection;
    private readonly AppDB _db;
    private readonly MusicRepository _repository;

    public MusicRepositoryDeleteTests()
    {
        _connection = new SqliteConnection("Data Source=:memory:;Foreign Keys=True");
        _connection.Open();

        var options = new DbContextOptionsBuilder<AppDB>()
            .UseSqlite(_connection)
            .Options;

        _db = new CascadeTestAppDb(options);
        _db.Database.EnsureCreated();
        _repository = new MusicRepository(_db);
    }

    /// <summary>
    /// Mirrors production FK: Fingerprints.MusicId → Musics.Id with ON DELETE CASCADE.
    /// </summary>
    private sealed class CascadeTestAppDb(DbContextOptions<AppDB> options) : AppDB(options)
    {
        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);

            builder.Entity<FingerprintEntity>()
                .HasOne(f => f.Music)
                .WithMany()
                .HasForeignKey(f => f.MusicId)
                .OnDelete(DeleteBehavior.Cascade);
        }
    }

    [Fact]
    public async Task DeleteAsync_RemovesMusic_AndFingerprintsViaForeignKeyCascade()
    {
        var artist = new ArtistEntity { Name = "Cascade Artist" };
        _db.Artists.Add(artist);
        await _db.SaveChangesAsync();

        var album = new AlbumEntity
        {
            Title = "Cascade Album",
            ArtistId = artist.Id,
            CoverImageUrl = "",
            ReleaseYear = 2024,
        };
        _db.Albums.Add(album);
        await _db.SaveChangesAsync();

        var music = new MusicEntity
        {
            Title = "Cascade Track",
            Duration = 180,
            AlbumId = album.Id,
        };
        _db.Musics.Add(music);
        await _db.SaveChangesAsync();

        _db.Fingerprints.AddRange(
            new FingerprintEntity { MusicId = music.Id, Token = 42, AnchorTime = 100 },
            new FingerprintEntity { MusicId = music.Id, Token = 99, AnchorTime = 200 });
        await _db.SaveChangesAsync();

        (await _db.Fingerprints.CountAsync(f => f.MusicId == music.Id)).Should().Be(2);

        await _repository.DeleteAsync(music.Id);

        (await _db.Musics.FindAsync(music.Id)).Should().BeNull();
        (await _db.Fingerprints.CountAsync(f => f.MusicId == music.Id)).Should().Be(0);
    }

    [Fact]
    public async Task DeleteAsync_WhenMusicMissing_IsNoOp()
    {
        await _repository.DeleteAsync(999_999);

        (await _db.Fingerprints.CountAsync()).Should().Be(0);
    }

    public void Dispose()
    {
        _db.Dispose();
        _connection.Dispose();
    }
}
