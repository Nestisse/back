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
    public DbSet<FeaturingArtistEntity> FeaturingArtists { get; set; }

    public AppDB(DbContextOptions<AppDB> options) : base(options) { }

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<MusicEntity>().HasKey(m => m.Id);
        builder.Entity<AlbumEntity>().HasKey(a => a.Id);
        builder.Entity<ArtistEntity>().HasKey(ar => ar.Id);
        builder.Entity<FeaturingArtistEntity>().HasKey(far => new { far.MusicId, far.ArtistId });
        builder.Entity<FingerprintEntity>().HasKey(f => new { f.Token, f.AnchorTime, f.MusicId });


        builder.Entity<MusicEntity>()
            .HasOne(m => m.Album)
            .WithMany()
            .HasForeignKey(m => m.AlbumId);

        builder.Entity<AlbumEntity>()
            .HasOne(a => a.Artist)
            .WithMany()
            .HasForeignKey(a => a.ArtistId)
            .IsRequired();

        /*builder.Entity<ArtistEntity>()
            .HasMany<AlbumEntity>()
            .WithOne()
            .HasForeignKey(a => a.ArtistId);*/

        builder.Entity<FingerprintEntity>()
            .HasOne(f => f.Music)
            .WithMany()
            .HasForeignKey(f => f.MusicId)
            .IsRequired();
    }
}
