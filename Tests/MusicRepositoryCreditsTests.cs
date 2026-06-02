using Entities;
using FluentAssertions;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Repositories;
using Shared;

namespace Tests;

public class MusicRepositoryCreditsTests : IDisposable
{
    private readonly SqliteConnection _connection;
    private readonly AppDB _db;
    private readonly MusicRepository _repository;

    public MusicRepositoryCreditsTests()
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
    public async Task CreateCatalogAsync_KeepsMainArtistLiteralFromRequest()
    {
        var created = await _repository.CreateCatalogAsync(new MusicCatalogCreate
        {
            Title = "Track One",
            Duration = 120,
            AlbumTitle = "Pandemonium Reloaded",
            MainArtistName = "Vald, Vladimir Cauchemar, TODIEFOR",
            FeaturingArtistNames = [],
            Fingerprints = [new FingerprintCreateData { Token = 1, AnchorTime = 0 }],
        });

        created.Should().NotBeNull();
        created!.Album!.Artist!.Name.Should().Be("Vald, Vladimir Cauchemar, TODIEFOR");
        created.FeaturingArtists.Should().BeEmpty();
    }

    [Fact]
    public async Task CreateCatalogAsync_PersistsExplicitFeaturingNames()
    {
        var created = await _repository.CreateCatalogAsync(new MusicCatalogCreate
        {
            Title = "Feat Track",
            Duration = 90,
            AlbumTitle = "Test Album",
            MainArtistName = "Vald",
            FeaturingArtistNames = ["Vladimir Cauchemar", "TODIEFOR"],
            Fingerprints = [new FingerprintCreateData { Token = 2, AnchorTime = 1 }],
        });

        created.Should().NotBeNull();
        created!.FeaturingArtists.Select(a => a.Name)
            .Should()
            .BeEquivalentTo(["Vladimir Cauchemar", "TODIEFOR"]);
    }

    [Fact]
    public async Task CreateCatalogAsync_DedupesAccentVariantsOnSeparateCreates()
    {
        var first = await _repository.CreateCatalogAsync(new MusicCatalogCreate
        {
            Title = "Special",
            Duration = 200,
            AlbumTitle = "Trinity",
            MainArtistName = "Laylow",
            FeaturingArtistNames = ["Foushee"],
            Fingerprints = [new FingerprintCreateData { Token = 10, AnchorTime = 0 }],
        });

        var second = await _repository.CreateCatalogAsync(new MusicCatalogCreate
        {
            Title = "Other",
            Duration = 180,
            AlbumTitle = "Other Album",
            MainArtistName = "Laylow",
            FeaturingArtistNames = ["Fousheé"],
            Fingerprints = [new FingerprintCreateData { Token = 11, AnchorTime = 0 }],
        });

        first!.FeaturingArtists.Select(a => a.Name).Should().BeEquivalentTo(["Fousheé"]);
        second!.FeaturingArtists.Select(a => a.Name).Should().BeEquivalentTo(["Fousheé"]);

        var artistCount = await _db.Artists.CountAsync(a =>
            a.Name == "Fousheé" || a.Name == "Foushee");
        artistCount.Should().Be(1);
    }

    [Fact]
    public async Task CreateCatalogAsync_DedupesMainFromFeaturingList()
    {
        var created = await _repository.CreateCatalogAsync(new MusicCatalogCreate
        {
            Title = "Dedupe",
            Duration = 60,
            AlbumTitle = "Album",
            MainArtistName = "Vald",
            FeaturingArtistNames = ["Vald", "Echelon", "Echelon"],
            Fingerprints = [new FingerprintCreateData { Token = 3, AnchorTime = 0 }],
        });

        created!.FeaturingArtists.Select(a => a.Name)
            .Should()
            .BeEquivalentTo(["Echelon"]);
    }

    public void Dispose()
    {
        _db.Dispose();
        _connection.Dispose();
    }
}
