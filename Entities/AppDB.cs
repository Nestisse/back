using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace Entities;

public class AppDB : IdentityDbContext<IdentityUser, IdentityRole, string>
{
    public DbSet<ArtistEntity> Artists { get; set; }
    public DbSet<AlbumEntity> Albums { get; set; }
    public DbSet<MusicEntity> Musics { get; set; }
    public DbSet<FingerprintEntity> Fingerprints { get; set; }

    public AppDB(DbContextOptions<AppDB> options) : base(options) { }

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        // Ensure case-insensitive uniqueness for catalog naming in Postgres.
        // Requires a migration to run: CREATE EXTENSION IF NOT EXISTS citext;
        builder.HasPostgresExtension("citext");

        builder.Entity<MusicEntity>()
            .HasMany(m => m.FeaturingArtists)
            .WithMany(a => a.FeaturedOnMusics)
            .UsingEntity(j => j.ToTable("MusicFeaturingArtists"));

        builder.Entity<ArtistEntity>()
            .Property(a => a.Name)
            .HasColumnType("citext");

        builder.Entity<ArtistEntity>()
            .HasIndex(a => a.Name)
            .IsUnique();

        builder.Entity<AlbumEntity>()
            .Property(a => a.Title)
            .HasColumnType("citext");

        builder.Entity<AlbumEntity>()
            .HasIndex(a => new { a.ArtistId, a.Title })
            .IsUnique();

        builder.Entity<MusicEntity>()
            .Property(m => m.Title)
            .HasColumnType("citext");

        builder.Entity<MusicEntity>()
            .HasIndex(m => new { m.AlbumId, m.Title })
            .IsUnique();

        builder.Entity<FingerprintEntity>()
            .HasIndex(f => f.Token)
            .IncludeProperties(f => new { f.MusicId, f.AnchorTime });
    }
}
