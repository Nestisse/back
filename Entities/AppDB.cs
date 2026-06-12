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
    public DbSet<FingerprintMatchIndexEntity> FingerprintMatchIndex { get; set; }
    public DbSet<BlacklistedTokenEntity> BlacklistedTokens { get; set; }

    public AppDB(DbContextOptions<AppDB> options) : base(options) { }

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        // Postgres-only: case-insensitive catalog text (see [Column(TypeName = "citext")] on entities).
        builder.HasPostgresExtension("citext");

        builder.Entity<MusicEntity>()
            .HasMany(m => m.FeaturingArtists)
            .WithMany(a => a.FeaturedOnMusics)
            .UsingEntity(j => j.ToTable("MusicFeaturingArtists"));

        // INCLUDE columns have no data-annotation equivalent on Npgsql.
        builder.Entity<FingerprintEntity>()
            .HasIndex(f => f.Token)
            .IncludeProperties(f => new { f.MusicId, f.AnchorTime });

        builder.Entity<FingerprintMatchIndexEntity>()
            .HasIndex(f => f.Token)
            .IncludeProperties(f => new { f.MusicId, f.AnchorTime });

        builder.Entity<BlacklistedTokenEntity>(entity =>
        {
            entity.HasKey(b => b.Token);
            entity.Property(b => b.Token).ValueGeneratedNever();
        });
    }
}
