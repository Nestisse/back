using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace Entities;

public class AppDB : IdentityDbContext
{

    public DbSet<ArtistEntity> Artists { get; set; }
    public DbSet<AlbumEntity> Albums { get; set; }
    public DbSet<MusicEntity> Musics { get; set; }
    public DbSet<FingerprintEntity> Fingerprints { get; set; }
    public AppDB(DbContextOptions<AppDB> options) : base(options) { }

    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
    {
        if(!optionsBuilder.IsConfigured)
        {
            optionsBuilder.UseSqlite("Data Source=ShaZZamAlykum.db");
        }
    }
    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<MusicEntity>().HasKey(m => m.Id);
        builder.Entity<AlbumEntity>().HasKey(a => a.Id);
        builder.Entity<ArtistEntity>().HasKey(ar => ar.Id);
        builder.Entity<FingerprintEntity>().HasKey(f =>  new { f.Token, f.AnchorTime });

        builder.Entity<FingerprintEntity>().HasIndex(f=>f.Token);

        builder.Entity<MusicEntity>()
            .HasOne<AlbumEntity>()
            .WithMany()
            .HasForeignKey(m => m.AlbumId);

        builder.Entity<AlbumEntity>()
            .HasOne<ArtistEntity>()
            .WithMany()
            .HasForeignKey(a => a.ArtistId);

        builder.Entity<ArtistEntity>()
            .HasMany<AlbumEntity>()
            .WithOne()
            .HasForeignKey(a => a.ArtistId);

        builder.Entity<FingerprintEntity>()
            .HasOne<MusicEntity>()
            .WithMany()
            .HasForeignKey(f => f.MusicId);


    }

}
